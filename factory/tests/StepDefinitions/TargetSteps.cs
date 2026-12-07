using System.Text.Json;

public partial class FactorySteps
{
    [Given("the factory has staged and unstaged changes")]
    public void GivenTheFactoryHasStagedAndUnstagedChanges()
    {
        File.WriteAllText(Path.Combine(workspace, "unrelated-staged.txt"), "Original staged file\n");
        File.WriteAllText(Path.Combine(workspace, "unrelated-unstaged.txt"), "Original unstaged file\n");
        Git(workspace, "add", "--", "unrelated-staged.txt", "unrelated-unstaged.txt");
        Git(workspace, "commit", "-qm", "Prepare unrelated files");

        File.AppendAllText(Path.Combine(factoryCopy, "src", "Factory.csproj"), "\n");
        File.WriteAllText(Path.Combine(workspace, "unrelated-staged.txt"), "Student's staged edit\n");
        Git(workspace, "add", "--", "factory/src/Factory.csproj", "unrelated-staged.txt");
        File.WriteAllText(Path.Combine(workspace, "unrelated-staged.txt"), "Student's edit after staging\n");
        File.WriteAllText(Path.Combine(workspace, "unrelated-unstaged.txt"), "Student's unstaged edit\n");
        File.WriteAllText(Path.Combine(workspace, "unrelated-untracked.txt"), "Student's untracked file\n");
        File.AppendAllText(Path.Combine(factoryCopy, "src", "Program.cs"), "\n// Existing student edit.\n");
        preservationSnapshot = PreservedState();
    }

    private string PreservedState()
    {
        string[] paths = ["factory", "unrelated-staged.txt", "unrelated-unstaged.txt", "unrelated-untracked.txt"];
        return JsonSerializer.Serialize(new
        {
            FactoryFiles = SnapshotFiles(factoryCopy),
            UnrelatedFiles = paths.Skip(1).ToDictionary(path => path,
                path => File.ReadAllText(Path.Combine(workspace, path))),
            Status = Git(workspace, ["status", "--porcelain", "--untracked-files=all", "--", .. paths]),
            Index = Git(workspace, ["ls-files", "--stage", "--", .. paths]),
            Staged = Git(workspace, ["diff", "--cached", "--binary", "--", .. paths]),
            Unstaged = Git(workspace, ["diff", "--binary", "--", .. paths]),
            History = Git(workspace, ["log", "--format=%H", "--", .. paths])
        });
    }

    [Given("no target is chosen")]
    public void GivenNoTargetIsChosen() => targetChosen = false;

    [Given("the target folder does not exist")]
    public void GivenTheTargetFolderDoesNotExist() => Directory.Delete(target, recursive: true);

    [Given("the target is outside any Git repository")]
    public void GivenTheTargetIsOutsideAnyGitRepository()
    {
        target = Path.Combine(testRoot, "standalone-target");
        Directory.CreateDirectory(target);
        Assert.That(TargetRepository(), Is.Null, "This example needs a target outside every repository.");
    }

    [Then("the target uses the containing repository")]
    public void ThenTheTargetUsesTheContainingRepository()
    {
        Assert.That(Directory.Exists(target), Is.True, "The factory did not create the target.");
        Assert.That(TargetRepository(), Is.EqualTo(workspace));
        Assert.That(Directory.Exists(Path.Combine(target, ".git")), Is.False,
            "A nested repository was created inside the existing repository.");
        Assert.That(File.Exists(Path.Combine(target, ".git")), Is.False);
    }

    [Then("the target is a Git repository")]
    public void ThenTheTargetIsAGitRepository()
    {
        Assert.That(TargetRepository(), Is.EqualTo(target));
        Assert.That(Directory.Exists(Path.Combine(target, ".git")), Is.True);
    }

    [Then("the factory's own files and unrelated uncommitted changes are as they were")]
    public void ThenUnrelatedChangesArePreserved() =>
        Assert.That(PreservedState(), Is.EqualTo(preservationSnapshot),
            "The factory changed its own files, unrelated work, staging, or history.");

    [When("the factory builds the target {string} to completion")]
    public void WhenTheFactoryBuildsANamedTarget(string name)
    {
        target = Path.GetFullPath(name, workspace);
        RunFactory(true, name);
        AssertCompletedBuild();
        targetSnapshots.TryAdd(target, SnapshotFiles(target));
    }

    [When("the factory builds the same target using its absolute path")]
    public void WhenTheFactoryBuildsTheSameAbsoluteTarget()
    {
        RunFactory(true, target);
        AssertCompletedBuild();
    }

    private void AssertCompletedBuild()
    {
        Assert.That(lastRun!.ExitCode, Is.Zero, lastRun.Error);
        Assert.That(File.Exists(PlanPath), Is.True, "The completed build has no plan.");
        var tasks = Tasks();
        Assert.That(tasks.Select(task => task.Name), Is.EqualTo(new[] { "alpha", "beta" }));
        Assert.That(tasks.All(task => task.Done), Is.True, "The build did not finish all tasks.");
        foreach (var task in new[] { "alpha", "beta" })
            Assert.That(CommittedFile("HEAD", task + ".txt"), Is.EqualTo($"Work for {task}\n"));
        ThenTheCommittedPlanMatches();
        ThenTheTargetHasNoUncommittedChanges();
    }

    [Then("the target {string} is unchanged")]
    public void ThenTheNamedTargetIsUnchanged(string name)
    {
        var path = Path.GetFullPath(name, workspace);
        Assert.That(targetSnapshots.ContainsKey(path), Is.True, "No earlier build was recorded for this target.");
        Assert.That(SnapshotFiles(path), Is.EqualTo(targetSnapshots[path]));
    }

    [Then("the targets {string} and {string} each have their own completed plan and committed work")]
    public void ThenBothTargetsHaveTheirOwnCompletedWork(string first, string second)
    {
        var latestTarget = target;
        try
        {
            foreach (var name in new[] { first, second })
            {
                target = Path.GetFullPath(name, workspace);
                AssertCompletedBuild();
            }
        }
        finally
        {
            target = latestTarget;
        }
    }
}
