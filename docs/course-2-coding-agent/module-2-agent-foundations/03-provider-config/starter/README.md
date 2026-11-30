# Lesson 3: given code

Copy each file into the same folder in your app (`LocalAgent/`). They build together with the given code of Lessons 1 and 2.

| File | Goes to | Used in | What it is |
|---|---|---|---|
| [AppConfig.cs](Shared/Config/AppConfig.cs) | `Shared/Config/` | Exercise 4 | every field of `settings.json`, and the defaults |
| [ConfigStore.cs](Shared/Config/ConfigStore.cs) | `Shared/Config/` | Exercise 4 | reads and writes `settings.json`; a missing field takes its default, a broken file is left untouched |
| [ConfigValidator.cs](Shared/Config/ConfigValidator.cs) | `Shared/Config/` | Exercises 5 and 6 | one rule per field. **Exercise 6 asks you to add one rule yourself; its place is marked** |
| [AtomicFile.cs](Shared/Files/AtomicFile.cs) | `Shared/Files/` | Exercise 4 | writes a temporary file, then replaces the real one in one step |
| [ProviderErrors.cs](Shared/Providers/ProviderErrors.cs) | `Shared/Providers/` | Exercise 7 | `ProviderException`, and `Describe`, which turns a connection error into a message the user can act on |

If you wrote `AppConfig` and `ConfigStore` in Lesson 1 (full track), keep one version of each. These have every field from Lesson 1, plus `TimeoutSeconds` and `ServerContextSize`.

`AppConfig.Defaults` uses `AppSettings.MainFolder` from Lesson 1's minimum. The client library's error types come from `Microsoft.Extensions.AI.OpenAI`, which the app already references.

**Observe** (read the given code, then answer):
- `ConfigStore.Load` lays the file's fields over the defaults before it checks them. What would a user of an older `settings.json` see if it did not? (Try it: remove `timeoutSeconds` from your file.)
- Why does `ConfigValidator` never throw, and never write the file?
- `AtomicFile.Write` flushes to disk before it renames. What could a power cut leave behind without that line?
- `ProviderErrors.Describe` looks through the whole chain of inner exceptions. Stop the chat server and print the chain for one failed question. How many layers are there, and which one says "connection refused"?
