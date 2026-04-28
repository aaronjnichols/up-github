# Due Diligence Review Comments

## [P2] Avoid applying saved prompt to the wrong profile

File: `client/src/app/modules/dueDiligence/views/admin.ts:597-606`

The prompt-template admin UI has a race condition in the save-prompt success handler. If an admin saves a prompt and then selects a different report template before the POST completes, the handler updates the currently displayed `promptEditors` with the saved prompt returned for the previous profile.

That can show the previous profile's prompt under the newly selected template and let the admin accidentally save the wrong text.

Suggested fix: only update the editors when `selectedProfileId()` still matches the saved prompt's profile, or refresh the current selection after the profile list update.
