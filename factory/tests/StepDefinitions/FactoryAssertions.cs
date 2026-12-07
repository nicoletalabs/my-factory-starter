using System.Text.RegularExpressions;

public partial class FactorySteps
{
    [Then("pi has been called")]
    public void ThenPiHasBeenCalled() => AssertAgentCalled("pi");

    [Then("the chosen agent has been called")]
    public void ThenTheChosenAgentHasBeenCalled() => AssertAgentCalled("chosen-agent");

    private void AssertAgentCalled(string name)
    {
        Assert.That(AgentCalls().Any(call => call.GetProperty("agent").GetString() == name), Is.True,
            $"Expected the factory to call {name}, but no {name} call was recorded.");
        Assert.That(lastRun!.ExitCode, Is.Zero, lastRun.Error);
    }

    [Then("pi has not been called")]
    public void ThenPiHasNotBeenCalled() => Assert.That(
        AgentCalls().Any(call => call.GetProperty("agent").GetString() == "pi"), Is.False);

    [Then("no agent has been called")]
    public void ThenNoAgentHasBeenCalled() => Assert.That(AgentCalls(), Is.Empty);

    [Then("the agent has been called once")]
    public void ThenTheAgentHasBeenCalledOnce() => Assert.That(AgentCalls(), Has.Length.EqualTo(1));

    [Then("it reports that it could not run the agent")]
    public void ThenItReportsItCouldNotRunTheAgent() => AssertReportedError(
        @"(?is)(could not|cannot|failed|unable|not found|no such file).*agent|agent.*(could not|cannot|failed|unable|not found|no such file)");

    [Then("it reports that it could not read the agent's result")]
    public void ThenItReportsAnUnreadableResult() => AssertReportedError(
        @"(?is)(result|json).*(could not|cannot|fail|invalid|missing|no |not |unreadable)|(?:could not|cannot|fail|invalid|missing|no |not |unreadable).*(result|json)");

    [Then("it reports that there is no seed")]
    public void ThenItReportsNoSeed() => AssertReportedError(
        @"(?is)seed.*(missing|required|not |no |exist|choose|chosen)|(?:missing|required|not |no |exist|choose|chosen).*seed");

    [Then("it reports that a target is required")]
    public void ThenItReportsATargetIsRequired() => AssertReportedError(
        @"(?is)target.*(missing|required|not |no |choose|chosen)|(?:missing|required|not |no |choose|chosen).*target");

    private void AssertReportedError(string pattern)
    {
        Assert.That(lastRun!.ExitCode, Is.Not.Zero, "The factory should report failure with a nonzero exit code.");
        Assert.That(lastRun.Output + lastRun.Error, Does.Match(pattern), "Expected an explanation of this error.");
    }

    [Then("there is no plan")]
    public void ThenThereIsNoPlan() => Assert.That(File.Exists(PlanPath), Is.False);

    [Then("there is a plan")]
    public void ThenThereIsAPlan()
    {
        Assert.That(File.Exists(PlanPath), Is.True, $"Expected the agent's plan at {PlanPath}.");
        Assert.That(lastRun!.ExitCode, Is.Zero, lastRun.Error);
    }

    [Then("the plan has the tasks {string} and {string}, and no others")]
    public void ThenThePlanHasExactlyTheseTasks(string first, string second) =>
        Assert.That(Tasks().Select(task => task.Name), Is.EqualTo(new[] { first, second }));

    [Then("the plan still has those three tasks")]
    public void ThenThePlanStillHasThreeTasks() =>
        Assert.That(Tasks().Select(task => task.Name), Is.EqualTo(expectedTasks));

    [Then("the plan shows the first task as done")]
    public void ThenTheFirstTaskIsDone()
    {
        var tasks = Tasks();
        Assert.That(tasks.Select(task => task.Name), Is.EqualTo(expectedTasks));
        Assert.That(tasks[0].Done, Is.True, "The first task should be marked done.");
    }

    [Then("the plan shows the other two as not done")]
    public void ThenTheOtherTwoAreNotDone()
    {
        var tasks = Tasks();
        Assert.That(tasks, Has.Length.EqualTo(3));
        Assert.That(tasks.Skip(1).All(task => !task.Done), Is.True);
    }

    [Then("the plan shows the first two tasks as done")]
    public void ThenTheFirstTwoTasksAreDone()
    {
        var tasks = Tasks();
        Assert.That(tasks.Select(task => task.Name), Is.EqualTo(expectedTasks));
        Assert.That(tasks.Select(task => task.Done), Is.EqualTo(new[] { true, true, false }));
    }

    [Then("the plan shows every task as done")]
    public void ThenEveryTaskIsDone()
    {
        var tasks = Tasks();
        Assert.That(tasks.Select(task => task.Name), Is.EqualTo(expectedTasks));
        Assert.That(tasks.All(task => task.Done), Is.True);
    }

    [Then("the plan shows every task as not done")]
    public void ThenEveryTaskIsNotDone()
    {
        var tasks = Tasks();
        Assert.That(tasks.Select(task => task.Name), Is.EqualTo(expectedTasks));
        Assert.That(tasks.All(task => !task.Done), Is.True);
    }

    [Then("there are no new commits")]
    public void ThenThereAreNoNewCommits() => Assert.That(NewCommits(), Is.Empty);

    [Then("there are no new work commits")]
    public void ThenThereAreNoNewWorkCommits() => Assert.That(WorkCommits(), Is.Empty);

    [Then("there is one new work commit")]
    public void ThenThereIsOneNewWorkCommit() => Assert.That(WorkCommits(), Has.Length.EqualTo(1));

    [Then("there are three new work commits")]
    public void ThenThereAreThreeNewWorkCommits() => Assert.That(WorkCommits(), Has.Length.EqualTo(3));

    [Then("it contains the work for the first task")]
    public void ThenItContainsTheFirstTask() => AssertWorkInNewCommit("alpha");

    [Then("it contains the work for the second task")]
    public void ThenItContainsTheSecondTask() => AssertWorkInNewCommit("beta");

    private void AssertWorkInNewCommit(string task)
    {
        var commits = WorkCommits();
        Assert.That(commits, Has.Length.EqualTo(1));
        Assert.That(FilesInCommit(commits[0]), Does.Contain(task + ".txt"));
        Assert.That(CommittedFile(commits[0], task + ".txt"), Is.EqualTo($"Work for {task}\n"));
    }

    [Then("its only product file is SENTINEL")]
    public void ThenItsOnlyProductFileIsSentinel()
    {
        var commits = WorkCommits();
        Assert.That(commits, Has.Length.EqualTo(1));
        Assert.That(FilesInCommit(commits[0]).Where(path => !path.StartsWith(".factory/")),
            Is.EqualTo(new[] { "SENTINEL" }));
        Assert.That(CommittedFile(commits[0], "SENTINEL"), Is.EqualTo("Work for alpha\n"));
    }

    [Then("the work for alpha and beta has been committed")]
    public void ThenAlphaAndBetaHaveBeenCommitted()
    {
        Assert.That(WorkCommits(), Has.Length.EqualTo(2));
        foreach (var task in new[] { "alpha", "beta" })
            Assert.That(CommittedFile("HEAD", task + ".txt"), Is.EqualTo($"Work for {task}\n"));
    }

    private string CommittedFile(string commit, string file)
    {
        var repository = TargetRepository();
        Assert.That(repository, Is.Not.Null, "Expected a Git repository containing the target.");
        var relative = RelativeTarget(repository!);
        var path = relative == "." ? file : relative + "/" + file;
        return Git(repository!, "show", $"{commit}:{path}");
    }

    [Then("the committed plan matches the plan on disk")]
    public void ThenTheCommittedPlanMatches()
    {
        Assert.That(File.Exists(PlanPath), Is.True, "There is no plan on disk to compare.");
        Assert.That(CommittedFile("HEAD", ".factory/plan.md"), Is.EqualTo(File.ReadAllText(PlanPath)));
    }

    [Then("the target has no uncommitted changes")]
    public void ThenTheTargetHasNoUncommittedChanges()
    {
        var repository = TargetRepository();
        Assert.That(repository, Is.Not.Null);
        Assert.That(Git(repository!, "status", "--porcelain", "--untracked-files=all", "--", RelativeTarget(repository!)),
            Is.Empty, "The target still has uncommitted files.");
    }

    [Then(@"^the plan is \.factory/plan\.md in the target$")]
    public void ThenThePlanIsInTheTarget() => ThenThereIsAPlan();

    [Then("there is no plan in the factory's folder")]
    public void ThenThereIsNoPlanInTheFactoryFolder()
    {
        Assert.That(Directory.EnumerateFiles(factoryCopy, "plan.md", SearchOption.AllDirectories), Is.Empty);
    }

    [Then("the agent was pointed at the plan and at the seed")]
    public void ThenTheAgentWasPointedAtTheFiles()
    {
        var records = AgentCalls();
        Assert.That(records, Is.Not.Empty, "The agent was never called.");
        foreach (var call in records)
        {
            var prompt = string.Join('\n', call.GetProperty("arguments").EnumerateArray().Select(value => value.GetString()))
                + "\n" + call.GetProperty("input").GetString();
            Assert.That(prompt, Does.Contain(PlanPath));
            Assert.That(prompt, Does.Contain(seed));
            Assert.That(call.GetProperty("cwd").GetString(), Is.EqualTo(target));
        }
    }

    [Then("the agent was asked for a result with the field {string}")]
    public void ThenTheAgentWasAskedForAResult(string field)
    {
        var records = AgentCalls();
        Assert.That(records, Is.Not.Empty, "The agent was never called.");
        foreach (var call in records)
        {
            var prompt = string.Join('\n', call.GetProperty("arguments").EnumerateArray().Select(value => value.GetString()))
                + "\n" + call.GetProperty("input").GetString();
            Assert.That(prompt, Does.Match(@"(?i)\b" + Regex.Escape(field) + @"\b"));
            Assert.That(prompt, Does.Match(@"(?i)json|result|structured"));
        }
    }

    [Then("the factory has stopped")]
    public void ThenTheFactoryHasStopped()
    {
        Assert.That(lastRun, Is.Not.Null);
        Assert.That(lastRun!.TimedOut, Is.False);
    }
}
