# ClaudeCodeSkills — skills for designing and assessing code

A set of skills for [Claude Code](https://docs.claude.com/claude-code), Anthropic's CLI agent. The skills package
methodologies into an executable format: authoring technical specifications, strict formula-based code quality
assessment, and applied robustness assessment of code along scenario threads.

This folder holds the **source** of the skills. To make Claude Code use them, copy each skill into one of the standard
skill directories — see «Installation». In this project they are already copied into `.claude/skills/`.

## Contents

| Skill | Purpose | Triggers |
|-------|---------|----------|
| [tz-design](tz-design/SKILL.md) | Authoring a technical specification (TZ) for a new feature/subsystem, or a self-audit of an existing TZ. Two-tier document structure, calibrated to target maturity | "write it up as a TZ", "make a TZ", "draft a technical spec", "review this TZ", "assess the TZ for completeness" |
| [code-quality](code-quality/SKILL.md) | Strict Unity code quality assessment by formula with an architectural multiplier — the shape of code at rest. 4 branches by size (≤3000 LOC / 3000–12000 / partial / subjective) | "assess code quality", "run the criteria", "check the package quality" |
| [applied-quality](applied-quality/SKILL.md) | Applied quality assessment — code behaviour in motion: scenario threads input→output, their robustness, entanglement, recursion. Branches by size: mono (≤2000 LOC), sharding with graph reconstruction (2000–10000), partial (>10000) | "assess correctness / logic / adequacy / soundness of the package" — without the word "quality" |

## Workflow

```
New feature or node
  └─► tz-design            (author the TZ, agree on decisions)
        └─► (write code)
              ├─► code-quality      (code shape: sizes, duplication, metrics)
              └─► applied-quality   (behaviour: what breaks on re-entry, failure, interruption)
```

- **tz-design** — before implementation: critical review, data decomposition, structured document. Also audits an
  existing TZ.
- **code-quality** — after implementation or for auditing existing code. Returns a 0–10 score with an
  architectural-defect breakdown.
- **applied-quality** — after implementation. Complements code-quality rather than replacing it: that one looks at
  code at rest, this one at how a thread from input to output survives re-entry, failure and races.

## Installation

Claude Code loads skills from two locations:

| Scope | Path | When to use |
|-------|------|-------------|
| User | `~/.claude/skills/<skill-name>/SKILL.md` | All projects for current user |
| Project | `<project-root>/.claude/skills/<skill-name>/SKILL.md` | Only this project |

**Manual install:**

```bash
# User-level (all projects)
cp -r AITools/ClaudeCodeSkills/tz-design ~/.claude/skills/
cp -r AITools/ClaudeCodeSkills/code-quality ~/.claude/skills/
cp -r AITools/ClaudeCodeSkills/applied-quality ~/.claude/skills/

# Project-level (current project only)
mkdir -p .claude/skills
cp -r AITools/ClaudeCodeSkills/tz-design AITools/ClaudeCodeSkills/code-quality AITools/ClaudeCodeSkills/applied-quality .claude/skills/
```

Unity `.meta` files are not needed in `.claude/skills/` — delete them after copying.
After copying, Claude Code picks up the skills on next launch. List active skills via `/skills` in the CLI.

## Platform

The skills are written for **Claude Code** and use its tools (`Agent`, `Bash`, `Grep`, `Read`, `Edit`, `Write`, `Glob`).
Delegation conventions use `subagent_type=Explore`/`general-purpose` with a model hint (`haiku`/`sonnet`/`opus`).

For other LLM agent platforms (Cursor, Continue, OpenAI Assistants, Cline, Aider) you'll need to adapt:
- replace tool calls with platform equivalents;
- replace delegation (subagent with model X) with the available mechanism;
- the content (formulas, checklists, rubrics) ports unchanged.

## Skill lifecycle

`AITools/ClaudeCodeSkills/` is the **source of truth**. To change a skill:

1. Edit the file here.
2. Re-sync into `.claude/skills/<name>/` (or `~/.claude/skills/<name>/`).

Symlinks via `mklink` (Windows) or `ln -s` (Unix) work too, but complicate IDE editing and git history — a plain copy
is recommended.

## Related files

- [`Prompt code quality analysis.md`](../Prompt%20code%20quality%20analysis.md) — original LLM prompt for code quality
  analysis (earlier manual version). The `code-quality` skill extends it with branch A+ and a formal protocol.

## Versioning

The `description` frontmatter field is a trigger signal for Claude Code — change it carefully, as it affects how the
model recognizes the skill.
