# Factory: running and debugging

Run the commands below from the repository root. The factory is a C# console
program in `factory/src/Program.cs`; `bin/factory` launches it through .NET.
It is currently being built during homework 001. The course requirements live
in [spec/README.md](spec/README.md) and [spec/FACTORY.md](spec/FACTORY.md).

## Program arguments

```bash
bin/factory --seed <file> --target <folder> [--agent <executable>]
```

| Argument | Purpose | Current behavior |
| --- | --- | --- |
| `--target <folder>` | Select where the agent builds software. | Used as the agent's working directory. Relative paths resolve from the caller's directory. The folder must already exist inside a Git repository. |
| `--agent <executable>` | Choose the coding agent to invoke. | Optional; defaults to `pi`. Accepts an executable name on `PATH` or a path. |
| `--seed <file>` | Supply the description of what to build. | Part of the homework interface; currently ignored. Passing the resolved seed and plan paths to the agent is still to be implemented. |
| `--all` | Repeat passes until the agent reports completion. | Still to be implemented; currently ignored, so the factory runs only one pass. |

Argument validation is still to be implemented. Supply a target and a value
for every argument that takes one. Quote paths containing spaces.

Examples of the CLI shape:

```bash
# One pass using the default agent, pi.
bin/factory --seed tetris/spec.md --target tetris/tetris-001

# One pass using a different agent executable.
bin/factory --seed tetris/spec.md --target tetris/tetris-001 --agent /path/to/agent

# A target path containing spaces.
bin/factory --seed tetris/spec.md --target "build outputs/game 1"
```

These examples assume the target folder already exists in a Git repository.
The factory currently invokes the agent with `--print`, `--no-session`, and
a short prompt. After a successful agent exit, it stages and commits changes
within the target, including its plan. An unchanged target gets no commit.
Reading the agent's JSON result and handling its completion status are still
upcoming work.

## Compile and run tests

```bash
# Compile just the factory.
dotnet build factory/src/Factory.csproj

# Compile and run the default feature suite, excluding @real-agent examples.
factory/test

# Compile and run one scenario with detailed output.
dotnet test factory/tests/Factory.Tests.csproj \
  --filter 'TestCategory!=real-agent&Name=NoHarnessIsChosen' \
  --logger 'console;verbosity=normal'
```

Each scenario runs a copy of the factory in a temporary workspace with a fake
agent. The test steps are in `tests/StepDefinitions/`. Some scenarios will
fail while the factory is incomplete.

The factory runs as a separate process during these tests. Debugging the
test process lets you step through the step definitions. To step through
the factory itself, launch its compiled program as described below.

## Step through the factory in Codespaces

Use the C# debugger in VS Code. The Microsoft C# extension must be installed
in the Codespace; it is already installed in the current environment.

First prepare a temporary target and compile:

```bash
mkdir -p /tmp/factory-debug
git -C /tmp/factory-debug init
dotnet build factory/src/Factory.csproj
```

Create `.vscode/launch.json` at the repository root with the following
configuration. If the file already exists, add this entry to its
`configurations` array instead of replacing existing entries.

```json
{
  "version": "0.2.0",
  "configurations": [
    {
      "name": "Debug factory",
      "type": "coreclr",
      "request": "launch",
      "program": "${workspaceFolder}/factory/src/bin/Debug/net10.0/Factory.dll",
      "cwd": "${workspaceFolder}",
      "args": [
        "--seed", "tetris/spec.md",
        "--target", "/tmp/factory-debug",
        "--agent", "/bin/true"
      ],
      "console": "integratedTerminal"
    }
  ]
}
```

`/bin/true` is a stand-in agent that exits successfully without generating
files or contacting a model. With an empty target, the Git helper runs its
`add` and `diff` commands and skips the commit because nothing changed.

1. Open `factory/src/Program.cs` and click beside the line number containing
   `Git("add", "--", ".");` to set a breakpoint.
2. Open **Run and Debug**, select **Debug factory**, and start debugging.
3. When execution pauses, use **Step Into** (`F11`) to enter `Git(...)`.
4. Inspect `arguments` and `target` in **Variables**, or hover over them.
5. Use **Step Over** (`F10`) to execute each line. At `Process.Start`, Git
   runs as a separate process; the debugger stays in the factory's C# code.
6. Use **Step Out** (`Shift+F11`) to return to the caller, or **Continue**
   (`F5`) to resume. In the browser, use the debugger toolbar if a function
   key is intercepted.

You can also set a breakpoint at the first `Array.IndexOf` call to inspect
`args` and watch argument selection. Rebuild after each code change before
starting another debug session; this launch configuration runs the existing
DLL and does not build automatically.

See the official [VS Code C# debugger settings](https://code.visualstudio.com/docs/csharp/debugger-settings)
for the meanings of `program`, `cwd`, and `args`.
