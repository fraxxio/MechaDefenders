# Pinned skills

`unity-pipeline/` is an unmodified copy of `skills/unity-pipeline` from
https://github.com/Unity-Technologies/skills at commit
`e1193de643289528359b5a59369f51e9ec9e2db5`, with that repository's LICENSE.md.
It was read in full before it was added (2026-12-21).

`unity-cli` from the same repository is left out on purpose. Its frontmatter has
`allowed-tools: Bash`, which pre-approves every Bash command while the skill is
active, and it tells agents to self-update the CLI, to install it with
`curl | bash`, and to start Editors with `unity open`, which bypasses
the launcher that the Editors here must be started with.
