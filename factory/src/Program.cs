using System.Diagnostics;

var targetIndex = Array.IndexOf(args, "--target");
var target = Path.GetFullPath(args[targetIndex + 1]);

var agentIndex = Array.IndexOf(args, "--agent");
var agentCommand = agentIndex >= 0
    ? args[agentIndex + 1]
    : "pi";

var start = new ProcessStartInfo(agentCommand)
{
    WorkingDirectory = target,
    RedirectStandardInput = true
};

start.ArgumentList.Add("--print");
start.ArgumentList.Add("--no-session");
start.ArgumentList.Add(
    "Write a plan, or do the next task and mark it done.");

using var agent = Process.Start(start)!;
agent.StandardInput.Close();
agent.WaitForExit();

if (agent.ExitCode == 0)
{
    Git("add", "--", ".");

    if (Git("diff", "--cached", "--quiet", "--", ".") == 1)
        Git("commit", "--only", "-m", "Factory pass", "--", ".");
}

Environment.ExitCode = agent.ExitCode;

int Git(params string[] arguments)
{
    var start = new ProcessStartInfo("git")
    {
        WorkingDirectory = target
    };

    foreach (var argument in arguments)
        start.ArgumentList.Add(argument);

    using var command = Process.Start(start)!;
    command.WaitForExit();
    return command.ExitCode;
}
