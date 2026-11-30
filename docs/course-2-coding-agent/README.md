# Course 2: Build a Local Coding Agent

A hands-on course in which you build a small, local coding agent in C#, from an empty console to a packaged tool. The agent works the way a tool like Claude Code works on the inside: a loop, tools, permissions, context management, memory, modes, and frontends. Everything runs on your own machine, with models served by `llama-server`.

**Two courses in this repository:**
- **The RAG course** (Course 1, `docs/course-1-local-rag/`). You build LocalAgent, a notes assistant with search, tools, and an eval harness. This course calls it "the RAG course" wherever it refers to it.
- **Course 2: this course** (`docs/course-2-coding-agent/`). You turn the same kind of app into a coding agent.

**Prerequisite:** the RAG course. Module 0 below links the RAG course lessons you need.

**Language:** English.

## What you will build

By the end you will have a console agent that:

- Sets itself up on first start: scans the machine by itself, shows the result for you to verify or change, asks the few questions it cannot answer, suggests a model, and guides the installation. Nothing is downloaded without your explicit yes. Every start asks which folder to work in.
- Reads and searches files, edits them with your approval, and runs an allowlist of commands.
- Manages its context window: shows how full it is, and compacts older turns when needed.
- Remembers things across sessions through a project memory file and saved sessions.
- Switches between **code mode** (act with permission rules) and **cowork mode** (plan first, work in steps, wait for approval).
- Extends through skills, custom commands, hooks, subagents, and external MCP tools.
- Separates its core from its frontend, so the console is one of several possible interfaces.
- Can be packaged for another person to install.

## How a lesson is built

Every lesson folder has the same four files:

| File | Purpose |
|---|---|
| `README.md` | The concept, the reasoning behind it, and the gotchas. Read it fully before the lab. |
| `exercises.md` | Step-by-step lab with checkpoints, observe questions, and discussion. Long on purpose. |
| `quiz.md` | Questions with an answer key and a scoring guide. |
| `review-checklist.md` | Things you can check, not things you believe. |
| `starter/` | **Given code**: complete `.cs` files, in the same folders as in your project. You copy them in (see "Write it, or given" below). |
| `finished/` | **The solution**: every file you write or change in the lesson, as it looks when all exercises are done. For when you are stuck: try first, then compare. |

Each lesson has one visual or user-experience item, so the work stays concrete. The list is in [OUTLINE.md](OUTLINE.md).

## Write it, or given

This course teaches how a coding agent works: the loop, tools, context, memory, permissions, and the safety gates around them. Code that does not teach that, such as console screens, JSON files, or reading the machine's hardware, is given, so your time goes to the learning goals. Every piece of code in a lesson is one of three kinds, and the exercise says which:

| Kind | What you do | Examples |
|---|---|---|
| **Write it** | The learning goal. You write it from the shell and the checkpoints. | the agent loop and streaming, tool definitions, context assembly, token budget and compaction, permission rules, approval gates, path containment, the shell allowlist, subagents, the MCP client |
| **Given** | Copy the file from the lesson's `starter/` folder into the same folder in your project, then answer the Observe questions about it. Reading it is part of the lesson; typing it is not. | the working indicator, config load and save, console menus and prompts, diff rendering, session files, the machine scanner |
| **Optional** | Given code you may write yourself instead, from the shell in the exercise. | any given file, for practice |

**Stuck?** Each lesson's `finished/` folder holds the solution: every file you write or change in that lesson, complete, at the same path as in your project. Given files are not repeated there, unless the lesson changes one. Read it to get unstuck, then close it and write your own: copying the solution skips the part of the lesson that teaches.

Both folders are built lesson by lesson by [`starter-check/check.ps1`](starter-check/README.md), so a file that does not compile is caught before you copy or read it. The `starter/` and `finished/` folders exist for Lessons 1 to 3 so far; the other lessons get theirs one at a time, in the order of the fast track below.

## Module map

Each module is a folder. It has an overview (`README.md`) and its lessons inside.

- **[Module 0: Foundations (the RAG course)](module-0-foundations/README.md)**: read the RAG course lessons first.
- **[Module 1: Setup](module-1-setup/README.md)**
  - [01 First-run setup](module-1-setup/01-first-run-setup/README.md)
- **[Module 2: Agent foundations](module-2-agent-foundations/README.md)**
  - [02 The harness, again: streaming and feedback](module-2-agent-foundations/02-harness-streaming/README.md)
  - [03 Local model provider and config file](module-2-agent-foundations/03-provider-config/README.md)
  - [04 Settings and the `/settings` menu](module-2-agent-foundations/04-settings-menu/README.md)
  - [05 Read-only tools: read, list, search](module-2-agent-foundations/05-read-tools/README.md)
  - [06 Permissions: allow, ask, deny](module-2-agent-foundations/06-permissions/README.md)
- **[Module 3: Changing files safely](module-3-changing-files/README.md)**
  - [07 Write with approval and diffs](module-3-changing-files/07-write-approval/README.md)
  - [08 Edit and undo](module-3-changing-files/08-edit-undo/README.md)
  - [09 The shell tool and its allowlist](module-3-changing-files/09-shell-tool/README.md)
- **[Module 4: Context and memory](module-4-context-memory/README.md)**
  - [10 Context budget](module-4-context-memory/10-context-budget/README.md)
  - [11 Compaction](module-4-context-memory/11-compaction/README.md)
  - [12 Project memory](module-4-context-memory/12-project-memory/README.md)
  - [13 Sessions](module-4-context-memory/13-sessions/README.md)
- **[Module 5: Modes and cowork](module-5-modes-cowork/README.md)**
  - [14 Code mode and cowork mode](module-5-modes-cowork/14-modes-cowork/README.md)
  - [15 Shared notes and handoff](module-5-modes-cowork/15-shared-notes/README.md)
- **[Module 6: Extensibility](module-6-extensibility/README.md)**
  - [16 Skills](module-6-extensibility/16-skills/README.md)
  - [17 Custom commands](module-6-extensibility/17-custom-commands/README.md)
  - [18 Hooks](module-6-extensibility/18-hooks/README.md)
  - [19 Subagents](module-6-extensibility/19-subagents/README.md)
  - [20 External tools (MCP client)](module-6-extensibility/20-mcp-client/README.md)
- **[Module 7: Frontends and distribution](module-7-frontends-distribution/README.md)**
  - [21 API separation: core and frontends](module-7-frontends-distribution/21-api-separation/README.md)
  - [22 Downloading files safely](module-7-frontends-distribution/22-downloads/README.md)
  - [23 Packaging and first run](module-7-frontends-distribution/23-packaging/README.md)
- **[Module 8: Capstone](module-8-capstone/README.md)**
  - [24 Capstone: the agent on a sample project, measured](module-8-capstone/24-capstone/README.md)

## Time

Each lesson is planned for about three hours: reading, lab, and reflection. Module 1 and the capstone are longer. Plan a weekend for each module if you work evenings.

## Fast track

If your time is short, take the lessons that teach how the agent works, and come back to the rest later. Lesson 1 builds the product's installer, so on the fast track you only take its minimum: four given pieces, about 30 minutes ([Lesson 1, "Two ways through this lesson"](module-1-setup/01-first-run-setup/exercises.md)).

| Lesson | Fast track | What you write | What is given |
|---|---|---|---|
| 01 First-run setup | minimum only | (nothing on the fast track) | the slash-command registry, the main and working folders; on the full track also the machine scanner |
| 02 Streaming and feedback | core | streaming the answer, keeping partial text out of the history, tool calls that arrive in pieces, what a cancel leaves in the history | the working indicator, the Esc watcher, the timing line |
| 03 Provider and config file | core | the provider interface, the local and the fake provider, the context-size rule, reading the config | the config record, loader and validator, the atomic file write, connection-error messages |
| 04 Settings menu | later | effort levels and output style, which change what the model is asked | the settings store and the menu |
| 05 Read-only tools | core | path containment, the list, read, and search tools | binary-file detection |
| 06 Permissions | core | rules, modes, the permission engine, the checked tool call | the ask prompt, the decision log |
| 07 Write with approval | core | write proposals and applying them safely | diff rendering, file fingerprints |
| 08 Edit and undo | core | the edit tool and multi-step edits | the snapshot store, `/undo` |
| 09 Shell tool | core | the allowlist | the command runner with timeouts, the shell config |
| 10 Context budget | core | the context meter, token estimate, budget, and thresholds | |
| 11 Compaction | core | placeholders, the summary format, the compactor | `/compact` |
| 12 Project memory | core | project instructions, memory notes and the tool that proposes them | the git status reader, the secret check, `/memory` |
| 13 Sessions | later | what is restored on resume | session files, the session index |
| 14 Code mode and cowork | core | modes, the plan parser, the cowork runner | the plan file, the gate prompt |
| 15 Shared notes and handoff | later | the handoff checker | the notes reader, the handoff records |
| 16 Skills | core | the skill index and the load-skill tool | |
| 17 Custom commands | later | expanding a command into a prompt | the command loader |
| 18 Hooks | later | running hooks around tool calls | the hook loader |
| 19 Subagents | core | the subagent spec, its result, the runner | |
| 20 MCP client | core | the MCP connection | the server config |
| 21 API separation | later | the contract between core and frontend, the approval broker | the recording sink |
| 22 Downloads | later | the host policy and the fetcher | page-to-text conversion |
| 23 Packaging | later | (a release, not code) | |
| 24 Capstone | core | measuring the agent on a sample project | |

## Project layout

The app is organised in feature slices: one folder per feature under `Features/`, and a `Shared/` folder for code that two or more slices use. Logic files never call `Console`; screen files (names ending in `Screen`, `Prompt`, `Menu`, `Wizard`, or `Command`) draw and read input. Each lesson's exercises say which folder its code goes in. The layout and its five rules are in [Module 1, Lesson 1, section 3.10](module-1-setup/01-first-run-setup/README.md). In Module 7, Lesson 21, the logic files move into `LocalAgent.Core` with the same folders and namespaces, and the screen files stay in the console app.

## Rules that apply throughout

- **Token economy:** keep the system prompt short, truncate tool output and say how much was cut, and load memory and skills only when relevant.
- **Consent before action:** downloads, writes, and commands need a yes from the user. Reading and scanning do not.
- **No secrets in files:** the config file and memory files hold non-secret values only.
- **Measure every change:** each lesson that changes behaviour adds to the eval set or runs it, so you can see the effect in numbers.
- **You write what the lesson teaches; the rest is given:** for code you write, each exercise shows the types and method signatures, with comments on what each part must do. The bodies throw `NotImplementedException`, so the project builds while you work. You write the bodies. Given code comes complete, in the lesson's `starter/` folder (see "Write it, or given" above).
