# Galaxy Buds Studio — Windows 11 · Galaxy Buds3 FE

## הפעלה
1. חלץ את כל התיקייה.
2. לחץ פעמיים על `Start-Studio.bat`.
3. הממשק נפתח בדפדפן המקומי; שירות PowerShell פועל ברקע על localhost בלבד.

## מבנה
- `Start-Studio.bat` — הפעלה ראשית.
- `app/index.html` — ממשק עברי RTL.
- `app/server.ps1` — שירות מקומי ו-API.
- `app/scripts/Open-Buds-Control.bat` — פתיחת GalaxyBudsClient.
- `app/scripts/Install-Windows.bat` — התקנת מנוע השליטה.
- `app/scripts/Check-Buds-Connection.ps1` — בדיקת Bluetooth והתקנים.
- `app/scripts/Run-Diagnostics.bat` — הפעלת האבחון.

## API מקומי
- `GET /health` — בדיקת זמינות השירות.
- `GET /diagnostics` — אבחון קריאה בלבד.
- `POST /report` — יצירת דוח JSON בתיקיית Documents\GalaxyBudsStudio\Reports.
- `POST /launch-control` — ניסיון להפעיל GalaxyBudsClient אם הוא מותקן.

השירות מאזין רק ב-`127.0.0.1`; הוא אינו פתוח לרשת המקומית.

## מגבלות חשובות
הממשק שומר פרופילים והעדפות מקומיות. בחירת ANC, EQ או מגע בממשק אינה מוכיחה שהפקודה נשלחה לאוזניות. אין כרגע מימוש מאומת של פקודות אלה דרך ה-API. GalaxyBudsClient הוא מנוע חיצוני; תמיכת Buds3 FE אצלו סומנה כלא נבדקה ולכן יש לאמת בפועל.

## התקנה
`app/scripts/Install-Windows.bat` משתמש ב-winget אם זמין, אחרת פותח את דף ההורדה הרשמי.
