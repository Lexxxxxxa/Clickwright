<p align="center">
  <img src="logo.png" alt="Clickwright" width="128" height="128">
</p>

<h1 align="center">Clickwright</h1>

<p align="center">
  Автоклікер і рекордер макросів для Windows.<br>
  Кліки мишею та клавіатурою, запис дій і руху миші, редактор шляху.
</p>

<p align="center">
  <a href="https://github.com/Lexxxxxxa/Clickwright/releases/latest/download/Clickwright.exe"><img src="https://img.shields.io/badge/Завантажити-Clickwright.exe-3b82f6?style=for-the-badge&logo=windows&logoColor=white" alt="Завантажити"></a>
</p>

<p align="center">
  <a href="https://github.com/Lexxxxxxa/Clickwright/actions/workflows/ci.yml"><img src="https://github.com/Lexxxxxxa/Clickwright/actions/workflows/ci.yml/badge.svg" alt="CI"></a> <a href="https://github.com/Lexxxxxxa/Clickwright/releases/latest"><img src="https://img.shields.io/github/v/release/Lexxxxxxa/Clickwright?include_prereleases" alt="Release"></a> <a href="https://github.com/Lexxxxxxa/Clickwright/releases"><img src="https://img.shields.io/github/downloads/Lexxxxxxa/Clickwright/total" alt="Downloads"></a> <img src="https://img.shields.io/badge/Windows-10%20%7C%2011-0078d4?logo=windows" alt="Windows"> <img src="https://img.shields.io/badge/.NET-11-512bd4?logo=dotnet" alt=".NET 11"> <a href="../LICENSE.txt"><img src="https://img.shields.io/github/license/Lexxxxxxa/Clickwright" alt="Ліцензія MIT"></a>
</p>

<p align="center">
  <a href="../README.md">English</a> · <a href="README.de.md">Deutsch</a> · <b>Українська</b> · <a href="README.ru.md">Русский</a>
</p>

<p align="center">
  <img src="clicker.png" alt="Вкладка Click" width="300">
  &nbsp;&nbsp;
  <img src="macros.png" alt="Вкладка Macro з редактором шляху" width="460">
</p>

<p align="center">
  <sub>Знімки екрана зроблені з англійським інтерфейсом. Назви вкладок і кнопок нижче відповідають йому.</sub>
</p>

## Можливості

| | |
|---|---|
| **Автоклікер** | Миша або клавіатура, кнопка миші, одинарний, подвійний клік або утримання, поточний курсор або задана точка, певна кількість повторів або безкінечно |
| **Точний інтервал** | Години, хвилини, секунди й мілісекунди |
| **Макроси** | Кроки: клік, клавіша, пауза, рух. Додаються вручну або записуються. Макросів можна створити скільки завгодно |
| **Запис руху миші** | Шлях записується між кліками й відтворюється з тією самою швидкістю |
| **Редактор шляху** | Час руху, точність (проріджування точок) і заміна шляху прямою лінією, з попереднім переглядом кривої |
| **Гарячі клавіші** | Старт і стоп (за замовчуванням F2), запис кроків (за замовчуванням F8) і окрема клавіша запуску для кожного макросу |
| **Мови** | English, Deutsch, Русский, Українська |
| **Теми** | Три теми оформлення, заголовок вікна підлаштовується під тему |
| **Трей** | Згортання в трей, автозапуск разом із Windows, захист від другого запуску |
| **Без встановлення** | Один файл `.exe`, .NET встановлювати не потрібно |

## Завантажити

Остання версія: **[Clickwright.exe](https://github.com/Lexxxxxxa/Clickwright/releases/latest/download/Clickwright.exe)**. Усі версії лежать у розділі [Releases](https://github.com/Lexxxxxxa/Clickwright/releases).

> [!NOTE]
> Під час першого запуску Windows SmartScreen може показати попередження, бо файл не підписаний сертифікатом. Натисни **«Докладніше»**, потім **«Усе одно виконати»**.

## Як користуватися

### Click

Обери інтервал, тип введення (миша чи клавіатура), кнопку й тип кліку, позицію та кількість повторів. Натисни **Start** або клавішу старту й зупинки. Працює й тоді, коли вікно згорнуте.

### Macro

1. Створи макрос кнопкою **+**.
2. Додай кроки вручну кнопкою **Add step** або натисни **Record steps** (за замовчуванням F8), виконай дії й натисни ту саму клавішу ще раз.
3. Якщо ввімкнено **Record mouse movement**, записується й рух миші.
4. Обери крок руху, і праворуч з'явиться редактор шляху: час, точність і **Replace with straight line**.
5. Задай кількість повторів і, якщо потрібно, власну клавішу запуску макросу.

Запис починається лише тоді, коли ти сам його запустив.

### Settings

Мова, тема, гарячі клавіші, трей і автозапуск.

<details>
<summary>Де зберігаються налаштування</summary>

Налаштування й макроси лежать у файлі `%APPDATA%\Clickwright\settings.json`. Щоб скинути все, закрий застосунок і видали або перейменуй цей файл.

</details>

## Збирання з вихідного коду

Потрібні Windows і [.NET SDK](https://dotnet.microsoft.com/download) 11.

```
git clone https://github.com/Lexxxxxxa/Clickwright.git
cd Clickwright
dotnet build
dotnet test
dotnet run --project src/Clickwright.App
```

<details>
<summary>Структура проєкту</summary>

| Проєкт | Що всередині |
|---|---|
| `Clickwright.Core` | Модель макросів, рушії кліків і відтворення, редактор шляху, відкладене збереження. Не залежить від Windows, покритий тестами |
| `Clickwright.Infrastructure` | Введення, запис введення, гарячі клавіші й збереження налаштувань для Windows |
| `Clickwright.App` | Інтерфейс на WPF (MVVM, CommunityToolkit.Mvvm), локалізація, теми, трей |
| `Clickwright.Core.Tests` | Тести на xUnit |

Релізи збирає GitHub Actions: за тегом `v*` збирається самодостатній `Clickwright.exe` для win-x64 і викладається в Releases.

</details>

## Про цей проєкт

Clickwright — навчальний проєкт. Я зробив його, щоб випробувати себе в чистому коді й дотримуватися хороших практик програмування настільки послідовно, наскільки можу: невеликі зосереджені типи, один тип на файл, ядро, що не залежить від Windows чи інтерфейсу, юніт-тести, невеликі pull request-и та CI для кожної зміни.

Я впевнений, що тут є помилки й речі, які можна зробити краще. Якщо ти щось знайшов, будь ласка, [створи issue](https://github.com/Lexxxxxxa/Clickwright/issues) і опиши проблему чи свою пораду. Я хочу виправити це сам, бо сенс цього проєкту в тому, щоб навчатися й рости як розробник, тому прошу повідомляти про проблеми, а не надсилати pull request-и з виправленнями. Я відкритий до критики й радо обговорю будь-яке рішення в коді. Заздалегідь дякую всім, хто знайде на це час!

## Ліцензія

[MIT](../LICENSE.txt) © 2026 Lexxxxxxa