---
name: gmail-smtp-email-config
description: Email uses generic MailKit SMTP; configured for Gmail (was AWS SES) via appsettings MailSettings
metadata:
  type: project
---

`EmailService` (Infrastructure/Services/EmailService.cs) is provider-agnostic MailKit/MimeKit SMTP over StartTLS on port 587 — no provider-specific code. Switching from AWS SES to Gmail (2026-06-09) was a config-only change in `API/appsettings.json` `MailSettings`: Host `smtp.gmail.com`, Username/Mail `thanhdatho0@gmail.com`, Password = Gmail 16-char App Password (requires 2-Step Verification). `appsettings.json` is gitignored, so credentials aren't committed.

Related: [[architecture-conventions]].
