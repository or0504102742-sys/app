# מפת המאגר וכללי תחזוקה

## מקור אמת

- **יישום Windows הראשי:** `src/GalaxyBudsStudio.csproj`
- **חלון וממשק:** `src/MainWindow.xaml` ו־`src/MainWindow.xaml.cs`
- **פרוטוקול:** `src/Protocol/`
- **שירותים:** `src/Services/`
- **בדיקות:** `tests/GalaxyBudsStudio.Protocol.Tests/`
- **בנייה והפצה:** `.github/workflows/`, `scripts/`, `installer/`

קובצי HTML, BAT וגרסאות WPF ישנות שנשמרו בשורש או בתיקיות היסטוריות אינם מקור האמת של יישום WPF הפעיל.

## מפת תיקיות

| תיקייה/קובץ | ייעוד | מדיניות |
|---|---|---|
| `src/` | יישום WPF הראשי | פיתוח פעיל |
| `src/Protocol/` | פרוטוקול ופענוח נתונים | פיתוח פעיל; כל שינוי דורש בדיקות |
| `src/Services/` | Bluetooth, פקודות, AI מקומי ו־Copilot | פיתוח פעיל; אין להציג הצלחה ללא אימות |
| `src/Assets/` | משאבי תמונה | משאבי בנייה; חלקם נוצרים אוטומטית |
| `tests/` | בדיקות אוטומטיות | להרחיב יחד עם שינויי קוד |
| `scripts/` | כלי בנייה והכנת נכסים | לשמור על תאימות ל־workflows |
| `installer/` | קובצי הגדרת מתקין | מסלול הפצה פעיל |
| `.github/workflows/` | CI ואריזת גרסאות | לבדוק טריגרים ונתיבי קבצים לפני שינוי |
| `docs/` | תיעוד הפרויקט | לעדכן כאשר משתנים יכולות או תהליכים |
| `artwork/` | תמונות מקור באריזה | לא לשנות ללא בדיקת תהליך שחזור התמונות |
| `Buds3FE-Studio-Original/` | מקור היסטורי | לשימור בלבד עד בדיקת תלות |
| `Buds3FE-Windows-Installer/` | חבילת התקנה קודמת | לשימור; לבדוק שימוש לפני שינוי |
| `galaxy-buds-ai-studio/` | ממשק וכלים מדור קודם | לשימור; לא לבנות ממנו את יישום WPF |
| `index.html` וקובצי BAT/PS1 בשורש | קבצים מדור קודם/כלי עזר | לא נקודת כניסה לבניית WPF |

## תהליכי GitHub Actions שנמצאו

- `build-integrated-buds-copilot.yml` — תהליך הבנייה המשולב של יישום WPF ו־Buds Copilot, כולל בדיקת NuGet, בדיקות פרוטוקול, פרסום x64, ZIP, מתקין וסריקת ClamAV.
- `build-windows11.yml` — תהליך בנייה/אריזה נוסף ליישום Windows.
- `build-galaxy-buds-ai-studio.yml` ו־`build-galaxy-buds-ai-studio-package.yml` — תהליכי חבילה של מסלול AI Studio הוותיק.
- `build-buds3fe-offline.yml` — תהליך הפצה נפרד של חבילת Offline המבוססת על מנוע חיצוני.

יש כרגע כמה מסלולי בנייה והפצה במאגר. אין למחוק או לאחד אותם אוטומטית: תחילה יש לבדוק אילו תגיות, Releases, קישורים והרגלי הורדה תלויים בכל אחד מהם. בעתיד מומלץ לבחור תהליך הפצה ראשי אחד, ולהגדיר במפורש אילו תהליכים נשארים לצורך תאימות.

## כללי עבודה בטוחים

1. כל שינוי בקוד הראשי מתחיל מענף פיתוח המבוסס על `main`.
2. אין לבצע Force Push, מחיקה גורפת או העתקת תיקייה מעל תיקייה קיימת.
3. אין להזיז קבצים לפני חיפוש הפניות ב־YAML, PowerShell, קובצי פרויקט, מדריכים וקישורי Release.
4. Pull Request צריך לתאר את הקבצים ששונו, את הסיבה לשינוי ואת הבדיקות שבוצעו.
5. מיזוג מותר רק לאחר בדיקת diff ותוצאות CI.
6. תוצאת CI מוצלחת מאמתת את שלבי הבנייה שבוצעו; היא אינה מאמתת התנהגות מול אוזניות פיזיות.
7. נתוני חומרה יוצגו רק כאשר התקבלו נתונים תקינים. פעולות יסומנו כהצלחה רק לאחר אישור או read-back; ללא הוכחה יש להציג "לא ניתן לאמת".

## פקודות בדיקה מקומיות

```powershell
dotnet restore src/GalaxyBudsStudio.csproj
dotnet test tests/GalaxyBudsStudio.Protocol.Tests/GalaxyBudsStudio.Protocol.Tests.csproj --configuration Release
dotnet build src/GalaxyBudsStudio.csproj --configuration Release
```
