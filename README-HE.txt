# Galaxy Buds Studio – מדריך המאגר והיישום

יישום שולחני מקורי ל־Windows 11, המיועד לאוזניות Samsung Galaxy Buds3 FE (SM-R420). היישום הראשי נכתב ב־WPF וב־C# על בסיס ‎.NET 8.

## נקודת הכניסה הראשית

**קוד המקור הפעיל של יישום Windows נמצא בתיקייה `src/`.**  
אין להתייחס לקובץ `index.html` שבשורש כאל היישום השולחני. הוא נשמר כחומר ישן/נלווה בלבד, וכך גם התיקיות `galaxy-buds-ai-studio/` ו־`Buds3FE-Studio-Original/`. הן נשמרות כדי לא לאבד חומר קודם, אך אינן מקור האמת לבניית יישום WPF.

## מבנה המאגר

| נתיב | תפקיד |
|---|---|
| `src/` | יישום WPF הראשי: חלונות, משאבים, פרוטוקול, Bluetooth ושירותי Copilot |
| `src/Protocol/` | פענוח מסגרות ופרוטוקול Buds3 FE |
| `src/Services/` | שירותי Bluetooth, פקודות התקן, AI מקומי ו־Buds Copilot |
| `src/Assets/` | תמונות ומשאבי ממשק; חלק מהתמונות משוחזרים בתהליך הבנייה |
| `tests/` | בדיקות יחידה לפרוטוקול ולמפענח |
| `scripts/` | סקריפטים לבנייה, יצירת סמל, הכנת תמונות והרצה מקומית |
| `installer/` | הגדרות יצירת מתקין Windows |
| `.github/workflows/` | תהליכי CI לבדיקות, פרסום ואריזת גרסאות |
| `docs/` | תיעוד טכני, מגבלות, אבטחה, פרוטוקול וקבלה |
| `artwork/` | חומרי המקור לתמונות המוצר המשוחזרים בזמן הבנייה |
| `Buds3FE-Windows-Installer/` | חבילת התקנה ותיעוד של מסלול הפצה קודם |
| `Buds3FE-Studio-Original/` | עותק מקור היסטורי; אין לפתח בו את היישום הראשי |
| `galaxy-buds-ai-studio/` | גרסת ממשק/כלים קודמת; נשמרת לעיון ולא כיישום WPF הראשי |
| `index.html` וקובצי BAT/PS1 שבשורש | קבצים היסטוריים וכלי עזר; אין לערבב אותם בתהליך הבנייה הראשי |

## בנייה ובדיקות מקומיות

נדרשת סביבת Windows עם Visual Studio 2022 ורכיב ‎.NET desktop development, או ‎.NET 8 SDK.

```powershell
dotnet restore src/GalaxyBudsStudio.csproj
dotnet test tests/GalaxyBudsStudio.Protocol.Tests/GalaxyBudsStudio.Protocol.Tests.csproj --configuration Release
dotnet build src/GalaxyBudsStudio.csproj --configuration Release
```

תהליך GitHub Actions בשם **Build Integrated Galaxy Buds Studio + Buds Copilot** מבצע ביקורת חבילות NuGet, בדיקות פרוטוקול, פרסום Windows x64 עצמאי, יצירת ZIP ומתקין וסריקת אבטחה. תוצאות והרצות נמצאות בלשונית Actions במאגר.

## כללי עבודה ושמירה על הקוד

1. מפתחים את יישום Windows הראשי רק מתוך `src/`; בדיקות חדשות שייכות ל־`tests/`.
2. שינויי תיעוד שייכים ל־`docs/`; סקריפטים תפעוליים שייכים ל־`scripts/`.
3. אין למחוק או להזיז את התיקיות ההיסטוריות בלי לבדוק תחילה הפניות ב־workflows, בסקריפטים ובמסמכי ההתקנה.
4. עובדים בענף פיתוח נפרד ומגישים Pull Request ל־`main`. אין לבצע Force Push ואין לדרוס שינויים קיימים.
5. לפני מיזוג יש לבדוק את ה־diff ואת תוצאות כל הבדיקות הרלוונטיות. אין להציג בנייה מוצלחת כהוכחה שכל תכונת Bluetooth עובדת מול האוזניות.
6. נתוני סוללה יוצגו רק לאחר קבלת מידע תקין מההתקן. פעולה תסומן כהצלחה רק לאחר אישור או קריאה חוזרת המאמתים את התוצאה; אחרת יש להציג כישלון או "לא ניתן לאמת".
7. הגדרות ופרופילים מקומיים אינם הוכחה שההגדרות נכתבו לזיכרון האוזניות.

## מצב יכולות ומגבלות

יש לעיין ב־[`STATUS-AND-LIMITS.md`](docs/STATUS-AND-LIMITS.md), ב־[`Buds3FE-Protocol.md`](docs/Buds3FE-Protocol.md), ב־[`QUALITY-AND-ACCEPTANCE.md`](docs/QUALITY-AND-ACCEPTANCE.md) וב־[`SECURITY-AND-DISTRIBUTION.md`](docs/SECURITY-AND-DISTRIBUTION.md) לפני הפצה או שינוי של התנהגות חומרה.

זהו פרויקט עצמאי ואינו מוצר רשמי של Samsung. תמיכה בפרוטוקול ובתכונות Buds3 FE מחייבת אימות מול אוזניות פיזיות.
