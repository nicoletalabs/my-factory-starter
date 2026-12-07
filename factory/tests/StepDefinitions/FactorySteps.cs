using System.Diagnostics;
using System.Text.Json;

[Binding]
public partial class FactorySteps
{
    private string testRoot = "";
    private string workspace = "";
    private string factoryCopy = "";
    private string target = "";
    private string seed = "";
    private string fakeBin = "";
    private string calls = "";
    private string? agent;
    private bool seedChosen = true;
    private bool targetChosen = true;
    private readonly Dictionary<string, object> agentOptions = new();
    private readonly Dictionary<string, string> targetSnapshots = new();
    private HashSet<string> commitsBeforeRun = new();
    private CommandResult? lastRun;
    private string preservationSnapshot = "";
    private string[] expectedTasks = ["alpha", "beta"];

    private string PlanPath => Path.Combine(target, ".factory", "plan.md");

    [Given("a copy of the factory")]
    public void GivenACopyOfTheFactory()
    {
        var source = Path.GetFullPath("../../../../", TestContext.CurrentContext.TestDirectory);
        testRoot = Directory.CreateTempSubdirectory("factory-test-").FullName;
        workspace = Path.Combine(testRoot, "repository");
        factoryCopy = Path.Combine(workspace, "factory");
        Directory.CreateDirectory(Path.Combine(factoryCopy, "src"));
        File.Copy(Path.Combine(source, "factory"), Path.Combine(factoryCopy, "factory"));
        foreach (var file in Directory.EnumerateFiles(Path.Combine(source, "src"), "*", SearchOption.AllDirectories))
        {
            var relative = Path.GetRelativePath(Path.Combine(source, "src"), file);
            if (relative.Split(Path.DirectorySeparatorChar).Any(part => part is "bin" or "obj"))
                continue;
            var destination = Path.Combine(factoryCopy, "src", relative);
            Directory.CreateDirectory(Path.GetDirectoryName(destination)!);
            File.Copy(file, destination);
        }
        File.WriteAllText(Path.Combine(workspace, ".gitignore"), "factory/src/bin/\nfactory/src/obj/\n");
        Git(workspace, "init", "-q");
        Git(workspace, "config", "user.name", "Factory Test");
        Git(workspace, "config", "user.email", "factory-test@example.invalid");
    }

    [Given("a new target")]
    public void GivenANewTarget()
    {
        target = Path.Combine(workspace, "target");
        Directory.CreateDirectory(target);
    }

    [Given("a seed describing a game of Tetris")]
    public void GivenASeedDescribingAGameOfTetris()
    {
        seed = Path.Combine(workspace, "seed.md");
        File.WriteAllText(seed,
            "Build a game of Tetris that runs in the terminal. Start it with npm start.\n");
        Git(workspace, "add", "--", "factory", "seed.md", ".gitignore");
        Git(workspace, "commit", "-qm", "Initial test workspace");
    }

    [Given("the agent plans the tasks alpha and beta, and does one task a pass")]
    public void GivenTheAgentPlansAlphaAndBeta()
    {
        fakeBin = Path.Combine(testRoot, "fake-bin");
        calls = Path.Combine(testRoot, "agent-calls");
        Directory.CreateDirectory(fakeBin);
        Directory.CreateDirectory(calls);
        foreach (var name in new[] { "pi", "chosen-agent" })
        {
            var path = Path.Combine(fakeBin, name);
            File.WriteAllText(path, TestAgent.Script);
            if (!OperatingSystem.IsWindows())
                File.SetUnixFileMode(path,
                    UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
        }
        agent = Path.Combine(fakeBin, "chosen-agent");
    }

    [Given("no harness is chosen")]
    public void GivenNoHarnessIsChosen() => agent = null;

    [Given("the agent cannot be run")]
    public void GivenTheAgentCannotBeRun() => agent = Path.Combine(fakeBin, "missing-agent");

    [Given("no seed is chosen")]
    public void GivenNoSeedIsChosen() => seedChosen = false;

    [Given("the seed has been deleted")]
    public void GivenTheSeedHasBeenDeleted() => File.Delete(seed);

    [Given("no plan")]
    public void GivenNoPlan()
    {
        if (File.Exists(PlanPath))
            File.Delete(PlanPath);
    }

    [Given("a plan with three tasks, none of them done")]
    public void GivenAPlanWithThreeTasks() => PreparePlan(0);

    [Given("a plan whose first task is done")]
    public void GivenAPlanWhoseFirstTaskIsDone() => PreparePlan(1);

    [Given("a plan in which every task is done")]
    public void GivenACompletedPlan() => PreparePlan(3);

    private void PreparePlan(int completed)
    {
        expectedTasks = ["alpha", "beta", "gamma"];
        Directory.CreateDirectory(Path.GetDirectoryName(PlanPath)!);
        File.WriteAllLines(PlanPath, expectedTasks.Select((task, index) =>
            $"- [{(index < completed ? "x" : " ")}] {task}"));
        foreach (var task in expectedTasks.Take(completed))
            File.WriteAllText(Path.Combine(target, task + ".txt"), $"Work for {task}\n");
        Git(workspace, "add", "--", RelativeTarget(workspace));
        Git(workspace, "commit", "-qm", "Prepare the example's existing plan");
    }

    [Given("the agent writes a file called SENTINEL")]
    public void GivenTheAgentWritesSentinel() => agentOptions["product"] = "SENTINEL";

    [Given("the agent keeps its plan in prose")]
    public void GivenTheAgentKeepsItsPlanInProse() => agentOptions["prosePlan"] = true;

    [Given("the agent answers in prose, with no result")]
    public void GivenTheAgentAnswersInProse() => agentOptions["proseResult"] = true;

    [Given("the agent says {string} before its result")]
    public void GivenTheAgentTalksBeforeItsResult(string message) => agentOptions["chatter"] = message;

    [When("the factory runs one pass")]
    public void WhenTheFactoryRunsOnePass() => RunFactory(false);

    [When("the factory runs to completion")]
    public void WhenTheFactoryRunsToCompletion() => RunFactory(true);

    private void RunFactory(bool all, string? targetArgument = null)
    {
        File.WriteAllText(Path.Combine(testRoot, "agent-options.json"), JsonSerializer.Serialize(agentOptions));
        commitsBeforeRun = KnownCommits();
        var arguments = new List<string> { Path.Combine(factoryCopy, "factory") };
        if (seedChosen)
            arguments.AddRange(["--seed", Path.GetRelativePath(workspace, seed)]);
        if (targetChosen)
            arguments.AddRange(["--target", targetArgument ?? Path.GetRelativePath(workspace, target)]);
        if (agent is not null)
            arguments.AddRange(["--agent", agent]);
        if (all)
            arguments.Add("--all");
        lastRun = Execute("bash", arguments, workspace, new Dictionary<string, string>
        {
            ["PATH"] = fakeBin + Path.PathSeparator + Environment.GetEnvironmentVariable("PATH"),
            ["FACTORY_TEST_CALLS"] = calls,
            ["FACTORY_TEST_OPTIONS"] = Path.Combine(testRoot, "agent-options.json"),
            ["GIT_AUTHOR_NAME"] = "Factory Test",
            ["GIT_AUTHOR_EMAIL"] = "factory-test@example.invalid",
            ["GIT_COMMITTER_NAME"] = "Factory Test",
            ["GIT_COMMITTER_EMAIL"] = "factory-test@example.invalid"
        });
        TestContext.WriteLine(lastRun.Output);
        TestContext.WriteLine(lastRun.Error);
        Assert.That(lastRun.TimedOut, Is.False, "The factory did not stop within 30 seconds.");
    }

    private sealed record CommandResult(int ExitCode, string Output, string Error, bool TimedOut);

    private static CommandResult Execute(string command, IEnumerable<string> arguments, string cwd,
        Dictionary<string, string>? environment = null)
    {
        var start = new ProcessStartInfo(command)
        {
            WorkingDirectory = cwd,
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true
        };
        foreach (var argument in arguments)
            start.ArgumentList.Add(argument);
        if (environment is not null)
            foreach (var (key, value) in environment)
                start.Environment[key] = value;
        using var process = Process.Start(start)!;
        process.StandardInput.Close();
        var output = process.StandardOutput.ReadToEndAsync();
        var error = process.StandardError.ReadToEndAsync();
        var timedOut = !process.WaitForExit(30_000);
        if (timedOut)
        {
            process.Kill(entireProcessTree: true);
            process.WaitForExit();
        }
        return new(process.ExitCode, output.GetAwaiter().GetResult(), error.GetAwaiter().GetResult(), timedOut);
    }

    private static string Git(string cwd, params string[] arguments)
    {
        var result = Execute("git", arguments, cwd);
        Assert.That(result.TimedOut, Is.False, "A test Git command timed out.");
        Assert.That(result.ExitCode, Is.Zero, $"Test Git command failed: {string.Join(' ', arguments)}\n{result.Error}");
        return result.Output;
    }

    private string? TargetRepository()
    {
        var directory = target;
        while (!Directory.Exists(directory))
            directory = Path.GetDirectoryName(directory)!;
        var result = Execute("git", ["rev-parse", "--show-toplevel"], directory);
        return result.ExitCode == 0 ? result.Output.Trim() : null;
    }

    private HashSet<string> KnownCommits()
    {
        var repositories = new HashSet<string> { workspace };
        if (TargetRepository() is { } repository)
            repositories.Add(repository);
        return repositories.SelectMany(repo => Git(repo, "rev-list", "--all")
            .Split('\n', StringSplitOptions.RemoveEmptyEntries)).ToHashSet();
    }

    private string RelativeTarget(string repository) => Path.GetRelativePath(repository, target).Replace('\\', '/');

    private string[] NewCommits() => KnownCommits().Except(commitsBeforeRun).ToArray();

    private string[] FilesInCommit(string commit)
    {
        var repository = TargetRepository();
        Assert.That(repository, Is.Not.Null, "The target has no containing Git repository.");
        var relative = RelativeTarget(repository!);
        return Git(repository!, "diff-tree", "--root", "--no-commit-id", "--name-only", "-r", commit, "--", relative)
            .Split('\n', StringSplitOptions.RemoveEmptyEntries)
            .Select(path => relative == "." ? path : path[(relative.Length + 1)..]).ToArray();
    }

    private string[] WorkCommits() => NewCommits().Where(commit =>
        FilesInCommit(commit).Any(path => !path.StartsWith(".factory/"))).ToArray();

    private JsonElement[] AgentCalls() => Directory.EnumerateFiles(calls, "*.json")
        .Select(path => JsonSerializer.Deserialize<JsonElement>(File.ReadAllText(path))).ToArray();

    private (string Name, bool Done)[] Tasks()
    {
        Assert.That(File.Exists(PlanPath), Is.True, $"Expected a plan at {PlanPath}.");
        return File.ReadAllLines(PlanPath)
            .Where(line => line.StartsWith("- [ ] ") || line.StartsWith("- [x] "))
            .Select(line => (line[6..], line.StartsWith("- [x] "))).ToArray();
    }

    private static string SnapshotFiles(string directory)
    {
        if (!Directory.Exists(directory))
            return "<missing directory>";
        var files = new SortedDictionary<string, string>();
        foreach (var path in Directory.EnumerateFiles(directory, "*", SearchOption.AllDirectories))
        {
            var relative = Path.GetRelativePath(directory, path);
            if (relative.Split(Path.DirectorySeparatorChar).Any(part => part is ".git" or "bin" or "obj"))
                continue;
            files[relative] = Convert.ToBase64String(File.ReadAllBytes(path));
        }
        return JsonSerializer.Serialize(files);
    }

    [AfterScenario]
    public void CleanUp()
    {
        if (Directory.Exists(testRoot))
            Directory.Delete(testRoot, recursive: true);
    }
}
