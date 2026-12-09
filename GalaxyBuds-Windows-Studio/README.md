# GalaxyBuds-Windows-Studio

חבילת Windows 11 מקומית בעברית עבור Samsung Galaxy Buds3 FE.

## הפעלה
1. חלץ את כל התיקייה.
2. לחץ פעמיים על Start-Studio.bat.
3. הממשק ייפתח בכתובת מקומית במחשב. השאר את חלון PowerShell פתוח בזמן השימוש.
4. להתקנת מנוע שליטה חיצוני, הפעל app/scripts/Install-Windows.bat.
5. לפתיחת מנוע השליטה, הפעל app/scripts/Open-Buds-Control.bat.
6. לאבחון Bluetooth, הפעל app/scripts/Run-Diagnostics.bat.

## מבנה
- Start-Studio.bat — מפעיל את השרת המקומי.
- README.md — הוראות שימוש בעברית.
- app/index.html — ממשק RTL וניהול פרופילים.
- app/server.ps1 — שרת HTTP מקומי ב-127.0.0.1:47831 ו-API לקריאת מצב/אבחון.
- app/scripts — מתקין, פתיחת מנוע שליטה ואבחון Windows.

## מגבלות
הממשק שומר העדפות ופרופילים במחשב. הוא אינו שולח פקודות Bluetooth לאוזניות ואינו מבטיח שמירת הגדרות פיזית באוזניות. מנוע השליטה החיצוני הוא GalaxyBudsClient, פרויקט צד שלישי; יש לאמת תמיכה בפועל ב-Buds3 FE ובכל פקודה מול האוזניות. נתוני סוללה, ANC, מגע ו-EQ אינם מוצגים כנתונים חיים מתוך חבילה זו.

השרת, הממשק, הפרופילים וכלי האבחון המקומיים פועלים ללא אינטרנט. התקנת GalaxyBudsClient דרך winget או הורדתו דורשות אינטרנט, אלא אם קובץ ההתקנה נשמר מראש.

כלי האבחון הוא לקריאה בלבד. הוא מציג מידע על Windows והתקני Bluetooth ואינו מצמיד, מתחבר או משנה הגדרות. Galaxy Buds Studio אינו מוצר רשמי של Samsung.
