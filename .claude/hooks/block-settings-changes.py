import json, re, sys
# Refuses any shell command that touches Claude's settings files or these hooks,
# so no AI tool can give itself more permissions. Only the owner edits them, by hand.
d = json.load(sys.stdin)
cmd = str(d.get("tool_input", {}).get("command", ""))
if re.search(r"\.claude/settings(\.local)?\.json|managed-settings|block-settings-changes|\.claude/hooks", cmd):
    print(json.dumps({"hookSpecificOutput": {"hookEventName": "PreToolUse", "permissionDecision": "deny",
        "permissionDecisionReason": "Changing Claude's own settings is blocked. Only the user may edit these files, by hand."}}))
