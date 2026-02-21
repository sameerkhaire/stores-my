import smtplib
from email.message import EmailMessage
import os

smtp_server = os.environ.get("SMTP_SERVER")
smtp_port = int(os.environ.get("SMTP_PORT", 587))  
smtp_username = os.environ.get("SMTP_USERNAME")
smtp_password = os.environ.get("SMTP_PASSWORD") 
from_email = os.environ.get("FROM_EMAIL") 
env = os.environ.get("ENV")
to_email = os.environ.get("TO_EMAIL")
subject = f"Store APK and IPA - {env}"
s3_apk_url = os.environ.get("S3_APK_URL")

body = f"""\
Hello,

Please find the {env} APK and IPA files at the following URLs:


APK: {s3_apk_url}

Regards,
i3Store Pipeline
"""

# fallback if variable is not passed
if not s3_apk_url: 
    raise ValueError("S3_APK_URL not found in environment variables")

# === Build Email ===
msg = EmailMessage()
msg["Subject"] = subject
msg["From"] = from_email
msg["To"] = to_email
msg.set_content(body)

# === Send Email ===
try:
    with smtplib.SMTP(smtp_server, smtp_port) as server:
        server.starttls()
        server.login(smtp_username, smtp_password)
        server.send_message(msg)
        print("Email sent successfully.")
except Exception as e:
    print("Failed to send email:", str(e))
    raise
 