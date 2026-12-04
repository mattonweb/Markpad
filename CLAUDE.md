# CLAUDE.md — Markpad

## Recent changes (attended edits to this file — read, then carry on)

- **2026-12-04 (attended session with Matt): this file was written and the repository set up.** Nothing here has
  run yet. The solution does not exist until the first session creates it; the layout section below says where.

Orientation for Claude Code sessions in this repository. It is **public** and exists for one purpose: Markpad, a
Markdown viewer and editor for opening, editing and exporting `.md` files. It is a side project of Matt's. Build it
so that someone who clones the repository can read it: small, conventional, and explained by its own code and
comments rather than by anything outside the repository.

## Working agreement — Matt commits; you never do

All work happens on `main`. There are no feature branches, no pull requests and no pipeline. You change files in the
working tree, build and test, and stop. **Matt reviews the tree and makes every commit himself, under his own
identity.** A hook (`.claude/hooks/git-guardrail`, `handback` profile) denies `git commit`, `git push`, `git merge`,
`git rebase`, `git reset`, forced or destructive forms of the other git commands, and anything that rewrites history.
If it denies a command you were about to run, that is the agreement working, not a defect: do not look for another
way to make the same change.

- **End every session with a drafted commit message** in the form the `devops-git-conventions` skill gives
  (`.claude/skills/devops-git-conventions/references/commit-messages.md`): a Conventional Commits subject of at most
  72 characters, a body that says why, and a last line that names the verification you ran. Put it in your final
  message so Matt can paste it. Write it in his voice, in the first person or with no actor, since he is the one
  committing. A drafted message with no verification line means the work was not verified, and say so plainly if
  that is the case.
- **Leave the tree in a state that builds.** If you must stop midway, say exactly which files are half done.
- **Never touch files you did not change.** No reformatting passes, no `dotnet format` across the solution unless the
  session asks for it.
- **Read-only git is always fine:** `status`, `diff`, `log`, `show`, `branch`.

**This repository is public: nothing private goes into it.** No keys, no credentials, no connection strings, no
personal data, no reference to any other person's or company's internal systems, and nothing copied from a private
repository. Sample documents are invented and obviously so. If a request would put anything of that kind into the
tree, decline it and say why.

## Stack

- .NET 10 SDK (10.0.x is installed on this machine) and C# 14, the versions the house C# skill is written for.
- **The user-interface framework is not chosen.** Matt chooses it in the first session. Do not pick one, and do not
  create a project, until he has; then record the choice and its version here and in `README.md`.
- The Markdown parser and the export formats are not chosen either, and are recorded the same way when they are.
  Pin every dependency to one exact version.
- Tests: MSTest, written as the `code-csharp-mstest` skill describes.

## Layout (intended; created by the first session)

```
src/
  <Solution>.slnx                   the one solution file, named in the first session and recorded here
  Markpad.Application.<Host>/       the application; <Host> names the kind of host once the framework is chosen
  Markpad.Test.Unit/                its unit tests
  .editorconfig                     house copy, see below
```

Project names follow the `dotnet-solution-architecture` skill: `Markpad.<Kind>.<Name>`. Record the names chosen for
`<Solution>` and `<Host>` in this section in the same session that creates them, and add each later project here
when it is created.

## Skills: reached by junction, owned by Matt

`.claude/skills/` holds 5 Windows junctions, never copies, each gitignored. They point into the public
[Signalbox](https://github.com/mattonweb/Signalbox) repository, cloned at `C:\Source\Signalbox`; its `REPO-SETUP.md`
explains the mechanism.

| Skill | What it governs |
|---|---|
| `code-software-standards` | The language-neutral half of the house code standards, read before the language skill |
| `code-csharp-standards` | House C# rules: file layout, type taxonomy, method shape, the 500-line ceiling, allowed language features. Its enforceable half is `src/.editorconfig` plus the analyzers |
| `code-csharp-mstest` | How tests are written: naming, assertion patterns, structure |
| `dotnet-solution-architecture` | Which projects exist and what each may reference: `{{solution}}.{{kind}}.{{name}}` naming, the four project kinds, the dependency rules, and the public surface of a class library. Read it before creating a project or adding a project reference |
| `devops-git-conventions` | The commit-message form you draft for Matt. Its branch, pull-request and tag sections do not apply here; this repository has no branches and no pipeline |

⛔ **Matt owns every skill. Never edit a file under `.claude/skills/`**, however wrong it looks; report the defect in
your final message instead. Each skill there is a Windows junction to another repository, so an edit through it
lands in that repository's working tree.

**Commit scopes (`devops-git-conventions` section 3): one scope per drafted commit, from this list, or none when the
change spans the repository.** `app` (the application), `tests` (the unit tests), `deps` (package updates), `docs`
(`README.md`), `skills` (junctions and their gitignore lines), `charter` (this file). A scope that is not here is
added to this list in its own commit before the commit that uses it; never invented in the message.

**The 500-line ceiling (`code-csharp-standards` section 8): the named-exception list for this repository is
EMPTY**, and the repository starts with no files over it. A file that needs to exceed the ceiling gets its entry
here, with its line count and a reason, in the same session that creates it.

**Solution architecture (`dotnet-solution-architecture` section 7): adoption state `conforming`.** The solution does
not exist yet, so every project is created to the standard: one Application to start, and both test projects
optional. A capability that earns its own project is a `Markpad.Adapter.<Name>` or a `Markpad.Library.<Name>`; a
workflow across capabilities is a `Markpad.Orchestrator.<Name>`; the Application holds presentation and composition,
never application logic. A change that would break a dependency rule or make an internal type public is declined
with the reason.

The house `.editorconfig` (`src/.editorconfig`) and `.gitattributes` are verbatim copies of Signalbox's root files,
applied 2026-12-04. A copy that differs from Signalbox is drift: it is fixed in Signalbox first, never here.

## Session start

1. `git status` and `git log -1` in this repository, so you know what Matt last committed and whether the tree
   already holds uncommitted work from an earlier session. **Uncommitted work is Matt's to commit, not yours to
   discard.** Build on it or ask; never revert it.
2. Read this file in full. If a tool's behavior disagrees with it, stop that thread and report the surprise in your
   final message rather than working around it.
3. If the skills under `.claude/skills/` look stale or missing, say so; Matt pulls Signalbox. Do not pull it yourself.
