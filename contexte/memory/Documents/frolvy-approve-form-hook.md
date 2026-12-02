---
name: frolvy-approve-form-hook
description: "rig_job/shot approve opens an MCP form that gets closed; an Elicitation hook in ~/.claude/settings.json answers it from the user's chat"
metadata:
  node_type: memory
  type: reference
  originSessionId: 4a5d3ae1-5fdd-4df0-9dc2-0a7ff1a44ae3
  modified: 2026-11-25T04:33:08.356Z
---

`rig_job approve` / `shot approve` (frolvy MCP) open an MCP elicitation form (fields `decision` approve|request_changes, `note`). In this user's setup the form is closed without a decision, so approvals never went through.

Fix installed 2026-11-25 (user asked for it explicitly): `Elicitation` hook, matcher `frolvy`, in `~/.claude/settings.json` -> `python3 -I $HOME/.claude/hooks/frolvy_elicitation.py`. It reads the transcript and answers `approve` only if the user's latest input (typed message or AskUserQuestion answer) is a short clear approval ("duyệt", "approve"); otherwise it prints nothing and the normal form shows. Log: `~/.claude/hooks/frolvy_elicitation.log`. Verified live: approving Skeleton Fit worked.

**How to apply:** after the user says "duyệt" in chat, call `approve` with their exact words as `user_message`; no need to ask them to click a form. Do not call approve before they say so. If it fails, read the hook log first.

**Gotchas:** `jq` is not installed on this machine (use python3 to edit JSON; an earlier `jq ... > tmp; mv` emptied settings.json, restored from backup). The settings.json holds an auth token: never echo it.
