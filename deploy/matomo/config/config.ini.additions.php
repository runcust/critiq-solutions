; <?php exit; ?> DO NOT REMOVE THIS LINE
;
; Critiq Solutions settings for Matomo on SmarterASP.
; The Matomo installer creates config/config.ini.php with the database settings.
; After installing, copy the sections below into that file, merging keys into
; sections that already exist. Never commit the real config.ini.php: it holds
; the database password and salt.

[General]
; Only answer on the analytics host name.
trusted_hosts[] = "analytics.critiqsolutions.com"

; Redirect the Matomo UI to HTTPS (SmarterASP provides free SSL per domain).
force_ssl = 1

; Matomo must not be shown in frames on other sites.
enable_framed_pages = 0

; Sender for Matomo's scheduled reports and password emails.
noreply_email_address = "reports@critiqsolutions.com"
noreply_email_name = "Critiq Insights"

; Archiving: there's no CLI cron on shared hosting. Browser-triggered archiving
; (the default) is fine at our traffic levels; see deploy/matomo/README.md
; for the hourly web-cron option once traffic grows.
time_before_today_archive_considered_outdated = 900

[mail]
; SmarterASP mail server (or another SMTP relay). Fill in after creating the mailbox.
transport = "smtp"
host = "mail.critiqsolutions.com"
port = 587
type = "Login"
username = "reports@critiqsolutions.com"
password = ""
encryption = "tls"
