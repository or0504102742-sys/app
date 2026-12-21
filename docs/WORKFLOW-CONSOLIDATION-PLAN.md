# ממצאי ביקורת — Workflows, הפצה וקבצים היסטוריים

עודכן: 2026-12-21  
ענף ביקורת: `chore/audit-legacy-and-workflows`  
בסיס הביקורת: `main` בעת פתיחת הענף

## סיכום מנהלים

נמצאו חמישה workflows פעילים/נשמרים תחת `.github/workflows`. שניים מהם בונים את אותו יישום WPF ומפיקים ZIP/מתקין בעלי שמות זהים, ולכן שינויי קוד מסוימים ב-`main` עלולים להפעיל שתי בניות מקבילות וליצור artifacts כפולים. בנוסף קיימים שני workflows של ממשק AI Studio הישן, ו-workflow נוסף שמפרסם חבילת Offline המבוססת על GalaxyBudsClient חיצוני ל-GitHub Releases.

**המלצה:** לקבוע את `build-integrated-buds-copilot.yml` כתהליך CI והפצה ראשי ליישום WPF, לאחר תיקון ואימות שלו; להשאיר את יתר התהליכים ללא שינוי עד להחלטה מפורשת על תאימות והפצה. אין למחוק קבצים או לשנות תגיות/קישורי Release כחלק משלב הביקורת.

## מפת workflows

| קובץ | טריגרים שנמצאו | מה הוא בונה/מפרסם | הערכה |
|---|---|---|---|
| `build-integrated-buds-copilot.yml` | push ל-main ולמספר ענפי feature/security לפי paths; workflow_dispatch | WPF x64 self-contained, בדיקות פרוטוקול, ZIP, מתקין, בדיקת NuGet, ClamAV; שני artifacts | מועמד לתהליך הראשי |
| `build-windows11.yml` | push ל-main לפי paths; workflow_dispatch | אותו פרויקט WPF, ZIP ומתקין; artifact בשם `GalaxyBudsStudio-Windows11-Offline` | חופף במידה רבה לתהליך המשולב |
| `build-galaxy-buds-ai-studio.yml` | push לענף `feature/galaxy-buds-ai-studio` ולתיקייה הישנה; workflow_dispatch | ZIP של `galaxy-buds-ai-studio/` | מסלול legacy |
| `build-galaxy-buds-ai-studio-package.yml` | pull_request ל-main לפי paths של תיקיית legacy; push לענף `integrate/galaxy-buds-ai-studio-clean`; workflow_dispatch | ZIP ומתקין של ממשק legacy | מסלול legacy, עם טריגרים שאינם מיושרים לחלוטין |
| `build-buds3fe-offline.yml` | push ל-main כאשר משתנים קובצי `Buds3FE-Windows-Installer/`; workflow_dispatch | מוריד GalaxyBudsClient v5.2.1, מאמת SHA-256, אורז ZIP ומפרסם ל-GitHub Release | מסלול הפצה נפרד, בעל הרשאת כתיבה ל-Releases |

## ממצאים וסיכונים

### 1. בנייה כפולה של WPF

`build-integrated-buds-copilot.yml` ו-`build-windows11.yml` מופעלים שניהם ב-main על שינויים חופפים ב-`src/**`, `artwork/**`, `scripts/**`, `docs/**`, `installer/**` ו-`README-HE.txt`. שניהם בונים את `src/GalaxyBudsStudio.csproj`, משחזרים את התמונות, יוצרים אייקון, מפרסמים ZIP ומרכיבים מתקין.

שניהם מעלים artifact בשם `GalaxyBudsStudio-Windows11-Offline`. מאחר ש-artifacts שייכים להרצות נפרדות, אין כאן דריסה בין ההרצות, אך למשתמש נוצרים שני מקורות הורדה דומים ולא ברור איזה מהם הוא התוצר הקובע.

ה-workflow המשולב מוסיף בדיקות NuGet, בדיקות פרוטוקול וסריקת ClamAV, ומעלה artifact נפרד למתקין. לכן הוא מועמד עדיף להיות תהליך ההפצה הראשי — בכפוף לתיקון ובדיקת ההבדלים בפועל.

### 2. פערי טריגרים

ב-workflow המשולב רשימת paths כוללת את `README-HE.txt` ואת קובץ ה-workflow עצמו, אך אינה כוללת במפורש `README.md` או `.gitignore`. ב-workflow Windows11 רשימת paths דומה ואינה כוללת גם את `tests/**`. שינוי בקבצים אלה לא בהכרח יפעיל את תהליך הבנייה המתאים.

יש להגדיר במכוון האם שינוי תיעוד או קובצי תחזוקה אמור להפעיל build מלא, בדיקת תיעוד בלבד, או לא להפעיל workflow.

### 3. הפצה חיצונית באמצעות Release

`build-buds3fe-offline.yml` משתמש ב-`contents: write`, מוריד קובץ בינארי מפרויקט חיצוני, בודק hash קשיח, ואז מפרסם tag קבוע בשם `buds3fe-windows11-offline-3.0.0` עם `overwrite_files: true`.

זהו מסלול הפצה שונה מהיישום המקורי ב-WPF. אין לאחד אותו עם ה-WPF או לשנות את התג/קבצים לפני בדיקת ה-Releases הקיימים, משתמשים שמסתמכים על הקישור, ומדיניות הגרסאות. מומלץ בהמשך לצמצם הרשאות ולוודא שהפרסום מתבצע רק באירוע/אישור מתאים.

### 4. Workflows של AI Studio הישן

שני קובצי ה-workflow בודקים ומארזים את `galaxy-buds-ai-studio/`, שאינו יישום WPF הראשי לפי מבנה המאגר. אחד מופעל מענף feature ייעודי; השני מופעל ב-PR ל-main לפי שינויי legacy, אך ה-push שלו מוגדר לענף אחר.

אין למחוק אותם בשלב זה: ייתכן שהם משמשים לבדיקת תאימות או להורדת חבילות ישנות. יש לבדוק את היסטוריית ההרצות, Releases וקישורי ההורדה לפני השבתה.

### 5. סקריפטים כפולים ליצירת אייקון

נמצאו שני קבצים בעלי שמות הנבדלים רק באותיות גדולות/קטנות:
- `scripts/Create-AppIcon.ps1` — נוצר אייקון 64x64 באמצעות כתיבת ICO ישירה, ללא System.Drawing; זהו הקובץ שמופעל ב-workflows של WPF.
- `scripts/create-app-icon.ps1` — יוצר אייקון 256x256 באמצעות System.Drawing.

Windows משתמש בדרך כלל במערכת קבצים שאינה רגישה לאותיות גדולות/קטנות, ולכן שני שמות כאלה עלולים ליצור בעיות checkout או תחזוקה בסביבות מסוימות. אין למחוק אף אחד מהם לפני בדיקת כל ההפניות והיסטוריית השימוש. ההמלצה היא להשאיר סקריפט קנוני יחיד בשם אחיד, ולשנות הפניות באותו PR רק לאחר אימות.

### 6. סקריפט בנייה מקומי

`scripts/Build-Offline-Windows11.ps1` מבצע `dotnet publish` בלבד. הוא אינו מריץ בדיקות, אינו משחזר artwork ואינו יוצר מתקין/ZIP. יש לתעד אותו כפקודת publish מקומית ולא כתחליף מלא ל-workflow ההפצה.

### 7. מגבלות מוצר מול תוצרי build

ה-workflow המשולב עצמו כולל בהוראות האריזה הערה שפקודות ANC/EQ/נעילת מגע ואירועי מגע אינן ממומשות או מאומתות במהדורה הנבנית. לכן Build ירוק מאשר את תהליך הקומפילציה והאריזה בלבד; הוא אינו מוכיח שליטה מלאה באוזניות. יש לשמור את ההבחנה הזו גם בתיעוד ובתיאור ה-Releases.

## ארכיטקטורת יעד מומלצת

1. **WPF ראשי:** workflow יחיד `build-integrated-buds-copilot.yml` עבור בדיקות, publish, installer, ZIP, hashes וסריקת אבטחה.
2. **בדיקות PR:** workflow מהיר ל-restore/build/test ללא פרסום artifacts, בכל PR שמשנה קוד, בדיקות או תשתית build.
3. **הפצה:** יצירת artifacts ב-push ל-main; פרסום ל-GitHub Releases רק ב-tag מאושר או workflow_dispatch מוגן.
4. **Legacy AI Studio:** להשאיר זמנית workflows נפרדים ומסומנים legacy; להשבית רק לאחר אימות שאין צרכנים או Releases תלויים בהם.
5. **GalaxyBudsClient package:** להשאיר מסלול נפרד עם תיעוד ברור שהוא אריזה של מנוע חיצוני ולא אותו מוצר/בינארי של WPF.
6. **סקריפטים:** לבחור סקריפט אייקון יחיד, לשמור על שם קובץ עקבי, ולרכז פעולות publish/packaging כדי למנוע drift בין CI לבנייה מקומית.

## תוכנית ביצוע בטוחה

### שלב א — ביקורת (מסמך זה)
- למפות טריגרים, פרויקטים, פלטים והרשאות.
- לשמר את כל הקבצים וה-workflows.
- לא לשנות Release או artifact קיים.

### שלב ב — תיקון workflow ראשי
- להוסיף workflow בדיקות PR שאינו מפרסם.
- ליישר paths של workflow ההפצה הראשי.
- להחליט האם `build-windows11.yml` יושבת, תישאר manual-only או תוסר בעתיד.
- לוודא ששמות artifacts ותכולתם חד-משמעיים.
- להריץ build מלא ולבדוק ZIP/מתקין לפני שינוי מסלולי הפצה.

### שלב ג — legacy ו-Releases
- לבדוק הרצות אחרונות, תגיות, Releases וקישורים.
- לתעד הודעת מעבר/הפניה לפני השבתת workflow legacy.
- לבצע כל שינוי destructive ב-PR נפרד, עם בדיקת תלות ותוכנית rollback.

## גבולות השינוי בענף זה

בענף הביקורת מתווסף מסמך תיעוד בלבד. לא שונו workflows, קוד WPF, סקריפטים, מתקינים, תגיות או Releases. לא בוצעו מחיקות, העברות קבצים, Force Push או מיזוג ל-main.
