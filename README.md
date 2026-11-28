# Galaxy Buds Studio — מהדורה ל-Samsung Galaxy Buds3 FE

ממשק מקומי בעברית לניהול פרופילי שמע והעדפות עבור **Galaxy Buds3 FE**.

## התחלה מהירה ב-Windows
1. חלץ את כל הקבצים מאותו ZIP לתיקייה אחת.
2. הפעל את `Start-Studio.bat` כדי לפתוח את הממשק.
3. הפעל את `Install-Windows.bat` כדי להתקין את GalaxyBudsClient, מנוע שליטה חיצוני.
4. הפעל את `Open-Buds-Control.bat` כדי לפתוח את GalaxyBudsClient; אם הוא לא מותקן, הסקריפט יפתח את דף ההורדה הרשמי.
5. בחר את Galaxy Buds3 FE ופעל לפי אשף החיבור.
6. אם החיבור נכשל, הפעל את `Run-Diagnostics.bat`, ואז שלח את הפלט שמוצג.

## מה עובד בממשק הזה
- ממשק RTL בעברית שמכוון ל-Galaxy Buds3 FE.
- בחירת מצב שמע מועדף (כבוי / ANC / Ambient) ושמירת ההעדפה בפרופיל.
- EQ מקומי בן 9 רצועות.
- ארבע העדפות נוספות לפרופיל.
- שמירה אוטומטית ב-localStorage בדפדפן הנוכחי.
- שמירת מספר פרופילים בעלי שמות, טעינה ומחיקה.
- ייצוא וייבוא קובץ JSON להעברת פרופילים בין מחשבים.
- כלי התקנה ואבחון ל-Windows.

## מגבלה חשובה — שליטה פיזית באוזניות
`index.html` מנהל פרופילים מקומיים ואינו שולח בעצמו פקודות ANC / EQ / Touch לאוזניות. הפרוטוקול של Samsung משתמש בתקשורת Bluetooth SPP/RFCOMM, שאינה נפתחת ישירות מתוך דף HTML רגיל. לשם שליטה בפועל יש להשתמש ב-GalaxyBudsClient, פרויקט קוד פתוח נפרד. גרסת 5.2.0 הוסיפה תמיכה ב-Buds3 FE, אבל המפתחים ציינו אותה כלא נבדקה. לכן יש לאמת כל פעולה מול אוזניות פיזיות; אין הבטחה שכל פקודה תפעל.

בנוסף, EQ מותאם אישית בפרויקט החיצוני עשוי להישמר בהגדרות היישום ולהיות מוחל מחדש בחיבור הבא, ולא בהכרח להישמר בטבלת EQ קבועה בקושחת האוזניות. קובצי הפרופיל בחבילה זו נשמרים במחשב בלבד.

## פרטיות ואבטחה
- סקריפט האבחון הוא לקריאה בלבד: הוא מציג מידע על Bluetooth, התקני Buds והתקנת GalaxyBudsClient; אינו משנה הגדרות ואינו יוצר חיבור.
- GalaxyBudsClient הוא יישום צד שלישי ולא מוצר רשמי של Samsung. בפרויקט קיימות אפשרויות crowdsourcing ודיווח קריסות; יש לעיין בהגדרות הפרטיות שלו ולכבות אותן לפי העדפתך.
- אין להפעיל במקביל שני יישומי ניהול Bluetooth לאוזניות.

## קישורים
- GalaxyBudsClient: https://github.com/timschneeb/GalaxyBudsClient
- הורדת Windows רשמית: https://github.com/timschneeb/GalaxyBudsClient/releases/latest
- קוד מקור ורישיון GPL-3.0: https://github.com/timschneeb/GalaxyBudsClient

## מבנה הקבצים
- `index.html` — הממשק העברי.
- `Start-Studio.bat` — פותח את הממשק.
- `Open-Buds-Control.bat` — פותח את GalaxyBudsClient אם הוא מותקן; אחרת פותח את עמוד ההורדה הרשמי.
- `Install-Windows.bat` — מתקין את GalaxyBudsClient באמצעות winget או פותח את עמוד ההורדה.
- `Check-Buds-Connection.ps1` — אבחון Bluetooth והתקני Buds.
- `Run-Diagnostics.bat` — הפעלת כלי האבחון בלחיצה כפולה.
