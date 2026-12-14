# Alert emails

Prometheus evaluates the rules in `alerts.yml`; Alertmanager emails the firing ones to a temporary
email address. A temporary email site can only receive mail, so the emails are sent through a Gmail
account made only for alerts. (Delivering straight to the temporary email server would need port 25,
which most home and university networks block.)

## Setup

1. Open a temporary email site and copy the address. Put it in `to` in `alertmanager.yml`.
2. Create a Gmail account for alerts, turn on 2-step verification, then create an app password:
   Google Account -> Security -> 2-Step Verification -> App passwords.
3. Save the app password (16 characters, without spaces) in `alertmanager/smtp_password`.
   The file is in `.gitignore`: never commit it.
4. In `alertmanager.yml` set `from` and `auth_username` to the Gmail address.
5. Start the stack: `docker compose -f docker-compose.monitoring.yml up -d`
   (after changing anything in this folder: `docker compose -f docker-compose.monitoring.yml restart alertmanager`).

## Test

Stop the API. After about 30 s `ApiDown` fires (http://localhost:9090/alerts), and about 10 s later the email
arrives at the temporary address. Start the API again: a "resolved" email follows.

If nothing arrives, `docker logs alertmanager --tail 30` shows why:
- "Username and Password not accepted": wrong Gmail address or app password;
- "no such file": `alertmanager/smtp_password` is missing;
- no error: the temporary email site dropped the email, or its address has expired.
