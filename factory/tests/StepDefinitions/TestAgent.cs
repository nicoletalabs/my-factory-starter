internal static class TestAgent
{
    // This executable is written only into each example's temporary workspace.
    internal const string Script = """
        #!/usr/bin/env python3
        import json
        import os
        import re
        import sys
        from pathlib import Path

        calls = Path(os.environ["FACTORY_TEST_CALLS"])
        options = json.loads(Path(os.environ["FACTORY_TEST_OPTIONS"]).read_text())
        previous = [json.loads(path.read_text()) for path in calls.glob("*.json")]
        record = {
            "agent": Path(sys.argv[0]).name,
            "arguments": sys.argv[1:],
            "input": sys.stdin.read(),
            "cwd": os.getcwd()
        }

        def answer(result, action):
            record["action"] = action
            (calls / f"{len(previous) + 1}.json").write_text(json.dumps(record))
            if options.get("chatter"):
                print(options["chatter"])
            if options.get("proseResult"):
                print("I did some work, but have no JSON result to give you.")
            else:
                print(json.dumps(result))

        plan = Path(".factory/plan.md")
        prose = options.get("prosePlan", False)

        def write_plan(tasks):
            if prose:
                pending = ", ".join(name for name, done in tasks if not done) or "none"
                finished = ", ".join(name for name, done in tasks if done) or "none"
                plan.write_text(f"Pending jobs: {pending}.\nFinished jobs: {finished}.\n")
            else:
                plan.write_text("".join(f"- [{'x' if done else ' '}] {name}\n" for name, done in tasks))

        if not plan.exists():
            plan.parent.mkdir(parents=True, exist_ok=True)
            write_plan([("alpha", False), ("beta", False)])
            answer({"complete": False}, "plan")
        else:
            text = plan.read_text()
            if prose:
                pending = text.splitlines()[0].removeprefix("Pending jobs: ").removesuffix(".")
                finished = text.splitlines()[1].removeprefix("Finished jobs: ").removesuffix(".")
                tasks = [(name, False) for name in pending.split(", ") if name != "none"]
                tasks += [(name, True) for name in finished.split(", ") if name != "none"]
            else:
                tasks = [(name, mark.lower() == "x")
                         for mark, name in re.findall(r"^- \[([ xX])\] (.+)$", text, re.MULTILINE)]
            for index, (task, done) in enumerate(tasks):
                if not done:
                    Path(options.get("product", task + ".txt")).write_text(f"Work for {task}\n")
                    tasks[index] = (task, True)
                    write_plan(tasks)
                    # A separate final call tests recording plan updates after work commits.
                    answer({"complete": False, "task": task}, "task")
                    break
            else:
                did_work = any(call["cwd"] == os.getcwd() and call.get("action") == "task"
                               for call in previous)
                if did_work and not text.endswith("All tasks finished.\n"):
                    plan.write_text(text + "All tasks finished.\n")
                answer({"complete": True}, "complete")
        """;
}
