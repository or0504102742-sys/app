# Galaxy Buds AI Studio

מרכז שליטה ואבחון מקומי בעברית עבור Windows ואוזניות Samsung Galaxy Buds. הפרויקט משלב ממשק HUD, בדיקות Windows ועוזר מקומי.

## מה כלול
- ממשק עברי RTL עם מצב מערכת, תוצאות אבחון ועוזר Buds Copilot.
- בדיקת Bluetooth, שירות Windows, התקני Galaxy Buds והתקני שמע.
- Buds Copilot: מנוע כללים מקומי, ובאופן אופציונלי Ollama מקומי אם מותקן. לא נשלחת שאלה לענן.
- פעולות פתיחה, התקנה ושיקום Bluetooth נפרדות, ורק לאחר לחיצה ואישור מפורש.
- יצוא דוח אבחון לקובץ טקסט.

## הפעלה
1. חלץ את המאגר במחשב Windows 10/11.
2. לחץ פעמיים על `Start-Studio.bat`.
3. הממשק ייפתח בכתובת המקומית `http://127.0.0.1:8765/`.
4. השאר את חלון השרת פתוח בזמן השימוש. לסיום לחץ Ctrl+C בחלון השרת.

## דרישות
- Windows PowerShell 5.1 ומעלה.
- דפדפן מודרני.
- Ollama הוא רכיב אופציונלי בלבד; ללא Ollama פועל מנוע המלצות מקומי מבוסס כללים.
- התקנת GalaxyBudsClient דרך winget דורשת חיבור אינטרנט. לאחר התקנת התוכנות, הממשק והאבחון המקומי פועלים ללא ענן.

## הערות חשובות
- הממשק אינו תוכנה רשמית של Samsung.
- אבחון Windows אינו מוכיח שהאוזניות מחוברות בפועל ואינו קורא אחוזי סוללה.
- תמיכת GalaxyBudsClient בדגם Buds3 FE ופקודות ANC/מגע/EQ חייבת להיבדק מול האוזניות עצמן. אין להניח שפקודות אלו פועלות.
- הגדרות ופרופילים המוצגים בממשק אינם נכתבים פיזית לאוזניות.
- שיקום Bluetooth מפעיל מחדש את שירות Bluetooth של Windows ועלול לנתק זמנית התקני Bluetooth אחרים. הפעולה דורשת הרשאת מנהל ואישור UAC.
- הקוד אינו מפעיל תיקון, התקנה או שינוי מערכת אוטומטית בעקבות הודעת צ'אט.

## מבנה
```
galaxy-buds-ai-studio/
├── .gitignore
├── README.md
├── Start-Studio.bat
└── app/
    ├── index.html
    ├── server.ps1
    └── scripts/
        ├── Check-Buds-Connection.ps1
        ├── Self-Heal-Bluetooth.ps1
        ├── Open-Buds-Control.bat
        ├── Install-Windows.bat
        └── Run-Diagnostics.bat
```
