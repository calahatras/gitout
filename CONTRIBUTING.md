# Contributing to Gitout

Thanks for helping improve Gitout. This document describes the conventions used in the
project, mainly how commit messages are written.

The commit message format is loosely based on the
[Angular commit message guidelines](https://github.com/angular/angular/blob/main/CONTRIBUTING.md#-commit-message-format),
adapted to how commits have actually been written in this repository. When the git
history and this document disagree, follow this document for new commits.

## Why a commit message convention?

Gitout is a git client, and its own history is often read through its own log view. A
consistent format makes that history easy to scan:

- the **type** tells you what kind of change a commit is (new feature, bug fix, refactor);
- the **scope** tells you which part of the application it touches;
- the **summary** tells you what changed, in a single line.

## Commit message format

Each commit message consists of a **header**, an optional **body** and an optional
**footer**:

```
<header>
<BLANK LINE>
<body>
<BLANK LINE>
<footer>
```

### Commit message header

```
<type>(<scope>): <short summary>
  │       │             │
  │       │             └─⫸ Summary in present tense, imperative mood. Not capitalized. No period at the end.
  │       │
  │       └─⫸ Commit scope: the area, view or component affected (see "Scope" below)
  │
  └─⫸ Commit type: build|docs|enhancement|feature|fix|perf|refactor|test
```

The `<type>` and `<summary>` fields are mandatory. The `(<scope>)` field is strongly
recommended; nearly every commit in the history has one.

Keep the header short enough to read in the log view, preferably under 100 characters.
If you need more words to explain the change, put them in the body.

Examples from the history:

```
feature(log): user can cherry pick commits from log view
fix(log): allow parenthesis in branch names
enhancement(shell): show git commands with elapsed runtime in statusbar
refactor(worktree): if branch is checked out by worktree, allow user to remove worktree
build(gitout): update to dotnet 10, run analyzers to fix editorconfig issues
test(stage): use specific parameter since optional parameters are not allowed for linq expression
```

#### Type

Must be one of the following:

| Type          | Use it for                                                                                          | Example                                                          |
| ------------- | --------------------------------------------------------------------------------------------------- | ---------------------------------------------------------------- |
| `feature`     | A new capability the user did not have before                                                       | `feature(log): manage worktrees, create, switch, remove`         |
| `enhancement` | An improvement to an existing feature: UI polish, extra options, keybindings, better feedback       | `enhancement(log): show file icon next to file name`             |
| `fix`         | A bug fix                                                                                           | `fix(stage): ignore diff when a directory is selected`           |
| `refactor`    | A code change that neither fixes a bug nor adds a feature, including formatting and cleanup         | `refactor(*): run csharpier format`                              |
| `perf`        | A code change that improves performance                                                             | `perf(log): lazy load file entries in commit details`            |
| `build`       | Changes to the build system, project or solution files, target framework, or package dependencies   | `build(app): upgrade projects to .net 6`                         |
| `test`        | Adding missing tests or correcting existing tests                                                   | `test(GitOut): add test project to use for GitOut`               |
| `docs`        | Documentation only (`README`, `AGENTS.md`, `CONTRIBUTING.md`, XML doc comments)                    | `docs(contributing): describe commit message format`             |

Notes on choosing a type:

- **Gitout uses `feature`, not Angular's `feat`.** Write the word out in full.
- **`feature` vs `enhancement`:** if a user would describe it as "Gitout can now do X",
  it is a `feature`. If they would say "X now works better" or "X now looks nicer", it is
  an `enhancement`.
- `perf` and `docs` come from the Angular guidelines and have not been used in the
  history yet; prefer them over `refactor` or `feature` for those kinds of changes.
- Older commits use a few types that should **not** be used for new commits:

  | Legacy type          | Use instead                                    |
  | -------------------- | ---------------------------------------------- |
  | `enhance`            | `enhancement`                                  |
  | `clean`, `cleanup`   | `refactor`                                     |
  | `wip`                | don't commit work in progress to `main`; squash it first |
  | `epic`               | `feature`                                      |

#### Scope

The scope names the part of Gitout the change affects. Write it in lowercase when it
names an area of the application, and in its original PascalCase when it names a
specific class, control or project.

Commonly used scopes:

| Scope                          | Area                                                                   |
| ------------------------------ | ---------------------------------------------------------------------- |
| `log`                          | The Log page: commit graph, commit details, branches, stashes, worktrees |
| `stage`                        | The Stage page: workspace and index file lists, diffs, committing      |
| `diff`                         | Diff rendering and the diff control                                    |
| `shell`                        | The main window, title bar, navigation shell, status bar               |
| `settings`                     | The Settings page and persisted settings                               |
| `repositories`                 | The Workspaces / repository list page                                  |
| `git`                          | Git process execution and git command wrappers                         |
| `app`                          | Application-wide setup, startup, project configuration                 |
| `gitout`                       | The `GitOut` project as a whole (typically with `build`)                |
| `GitProcess`, `GitProperties`, … | A specific class, control or project                                 |
| `*`                            | Changes spread across the whole codebase                               |

Guidelines:

- Prefer an existing scope over inventing a new one. Check `git log` for how the same
  area was named before.
- When a change touches two areas, list both separated by a comma and a space, for
  example `enhancement(log, stash): ...`. Don't use other separators such as `|`.
- Use `*` for repository-wide changes such as formatting runs or fixing all build
  warnings: `fix(*): resolve build warnings and unit tests`.

#### Summary

Use the summary field to give a short description of the change:

- use the imperative, present tense: "add", not "added" nor "adds";
- don't capitalize the first letter;
- no period (`.`) at the end.

For user-facing changes it is also fine, and common in this project, to describe the
change from the user's point of view:

```
feature(log): user can create branch from commit context menu
feature(stage): user can change context lines around diff hunks
```

A short "why" may follow a comma when it fits on the line:

```
fix(GitProcess): use signals to trigger exit since data can be processed after Exit event is called
```

### Commit message body

The body is optional. Add one when the header alone doesn't explain the change, for
example to:

- explain **why** the change was made, or why a particular approach was chosen;
- list the individual changes in a larger commit;
- note side effects or risks a reviewer should know about.

Use the imperative, present tense, as in the summary. Wrap lines at around 72
characters. Lists may use `-` or `*` bullets.

```
fix(GitDiffControl): show correct line number next to line and do not break header lines

Line numbers were not displayed on the correct line, so an empty line number is
inserted to offset to the correct line.
Header lines are also measured for width to avoid line breaks if they are the
longest line in the hunk.
```

```
refactor(log): use writeable options class to update config file

- move option for spaces to view options in log page
- use converter instead of separate flags for file view options in log page
- GitDiffControl reacts to changes to ShowSpacesAsDots and rerenders file diff
```

### Commit message footer

The footer is optional and holds references and trailers, each on its own line.

**Issue references.** Reference the issue a commit resolves with `fixes` or `resolves`
followed by the issue key:

```
fix(gitlog): order commits in date-order

See https://git-scm.com/docs/git-log#_commit_ordering for more information.

fixes go-89
```

**Co-authors.** Credit everyone who worked on the change with a `Co-authored-by` trailer
in the standard git format:

```
Co-authored-by: Name <email@example.com>
```

**Breaking changes.** Gitout is an application, not a library, so breaking changes are
rare. If a change breaks something users depend on, such as the format of the settings
file or a command line argument, start the footer with `BREAKING CHANGE:` followed by a
description of what breaks and how users should migrate:

```
BREAKING CHANGE: <breaking change summary>
<BLANK LINE>
<breaking change description and migration instructions>
```

## Revert commits

If the commit reverts a previous commit, it should begin with `revert: `, followed by the
header of the reverted commit. The body should say `This reverts commit <SHA>`, where
`<SHA>` is the hash of the commit being reverted, followed by the reason for the revert:

```
revert: fix(GitDiffControl): show correct line number next to line and do not break header lines

This reverts commit 37da808bb534d8e0d16a33b475edac2234d7cf78.

<reason for the revert>
```

## Code style

Code style is described in [AGENTS.md](AGENTS.md) and enforced by
[`.editorconfig`](.editorconfig) and CSharpier. Run the formatter and `dotnet test`
before committing. If a commit only reformats code, give it its own `refactor` commit so
behavioral changes are easy to review.
