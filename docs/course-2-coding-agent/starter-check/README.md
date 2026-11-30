# starter-check

Builds the course's code lesson by lesson: the given code (`starter/`) and the solutions (`finished/`).

For lesson N, [check.ps1](check.ps1) copies the `starter/` and `finished/` files of lessons 1 to N into one folder and builds it. A later lesson's file replaces an earlier lesson's file at the same path, because the code grows lesson by lesson: `AgentLoop.cs`, for example, changes in almost every lesson.

```powershell
.\check.ps1                                 # every lesson, on its own
.\check.ps1 -Lesson 3                       # one lesson
.\check.ps1 -AppFolder C:\Repos\LocalAgent  # laid over a copy of your app, Program.cs included
```

- **On its own**, the files are built with [template.csproj](template.csproj), and warnings count as errors. `Program.cs` files are left out, because they use the RAG course's code.
- **With `-AppFolder`**, the files are laid over the last commit of that app (`git archive HEAD`, so work in progress does not count), and the app's own project is built, `Program.cs` included.

The builds use `-nodeReuse:false -p:UseSharedCompilation=false`, so no compiler process stays running afterwards to lock files and block Visual Studio.

**Rules for given code (`starter/`)**

- It is complete: no `NotImplementedException`. Code the student writes stays in the exercise as a shell.
- It compiles together with the given code and solutions of every earlier lesson.
- Its first line says where it goes: `// Given code (Course 2, Lesson N). Copy to <folder>/<file>.`
- A lesson that changes an earlier lesson's given file gives the whole new file, not a patch.

**Rules for solutions (`finished/`)**

- Every file the student writes or changes in the lesson, whole, as it is after the last exercise. Given files are not repeated, unless the lesson changes them.
- Its first line says what it is: `// Finished code (Course 2, Lesson N): <folder>/<file> ...`.
- Comments point to the exercise each part answers, so a student can find the part they are stuck on.
- Each solution is run against its lesson's checkpoints before it is added, not only built.
