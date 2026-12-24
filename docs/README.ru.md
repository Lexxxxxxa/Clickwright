<p align="center">
  <img src="logo.png" alt="Clickwright" width="128" height="128">
</p>

<h1 align="center">Clickwright</h1>

<p align="center">
  Автокликер и рекордер макросов для Windows.<br>
  Клики мышью и клавиатурой, запись действий и движения мыши, редактор пути.
</p>

<p align="center">
  <a href="https://github.com/Lexxxxxxa/Clickwright/releases/latest/download/Clickwright.exe"><img src="https://img.shields.io/badge/Скачать-Clickwright.exe-3b82f6?style=for-the-badge&logo=windows&logoColor=white" alt="Скачать"></a>
</p>

<p align="center">
  <a href="https://github.com/Lexxxxxxa/Clickwright/actions/workflows/ci.yml"><img src="https://github.com/Lexxxxxxa/Clickwright/actions/workflows/ci.yml/badge.svg" alt="CI"></a> <a href="https://github.com/Lexxxxxxa/Clickwright/releases/latest"><img src="https://img.shields.io/github/v/release/Lexxxxxxa/Clickwright?include_prereleases" alt="Release"></a> <a href="https://github.com/Lexxxxxxa/Clickwright/releases"><img src="https://img.shields.io/github/downloads/Lexxxxxxa/Clickwright/total" alt="Downloads"></a> <img src="https://img.shields.io/badge/Windows-10%20%7C%2011-0078d4?logo=windows" alt="Windows"> <img src="https://img.shields.io/badge/.NET-11-512bd4?logo=dotnet" alt=".NET 11"> <a href="../LICENSE.txt"><img src="https://img.shields.io/github/license/Lexxxxxxa/Clickwright" alt="Лицензия MIT"></a>
</p>

<p align="center">
  <a href="../README.md">English</a> · <a href="README.de.md">Deutsch</a> · <a href="README.uk.md">Українська</a> · <b>Русский</b>
</p>

<p align="center">
  <img src="clicker.png" alt="Вкладка Click" width="300">
  &nbsp;&nbsp;
  <img src="macros.png" alt="Вкладка Macro с редактором пути" width="460">
</p>

<p align="center">
  <sub>Скриншоты сделаны с английским интерфейсом. Названия вкладок и кнопок ниже соответствуют ему.</sub>
</p>

## Возможности

| | |
|---|---|
| **Автокликер** | Мышь или клавиатура, кнопка мыши, одинарный, двойной клик или удержание, текущий курсор или заданная точка, фиксированное число повторов или бесконечно |
| **Точный интервал** | Часы, минуты, секунды и миллисекунды |
| **Макросы** | Шаги: клик, клавиша, пауза, движение. Добавляются вручную или записываются. Макросов можно сделать сколько угодно |
| **Запись движения мыши** | Путь записывается между кликами и воспроизводится с той же скоростью |
| **Редактор пути** | Время движения, точность (прореживание точек) и замена пути прямой линией, с предпросмотром кривой |
| **Горячие клавиши** | Старт и стоп (по умолчанию F2), запись шагов (по умолчанию F8) и отдельная клавиша запуска для каждого макроса |
| **Языки** | English, Deutsch, Русский, Українська |
| **Темы** | Три темы оформления, заголовок окна подстраивается под тему |
| **Трей** | Сворачивание в трей, автозапуск вместе с Windows, защита от второго запуска |
| **Без установки** | Один файл `.exe`, .NET ставить не нужно |

## Скачать

Последняя версия: **[Clickwright.exe](https://github.com/Lexxxxxxa/Clickwright/releases/latest/download/Clickwright.exe)**. Все версии лежат в разделе [Releases](https://github.com/Lexxxxxxa/Clickwright/releases).

> [!NOTE]
> При первом запуске Windows SmartScreen может показать предупреждение, потому что файл не подписан сертификатом. Нажми **«Подробнее»**, затем **«Выполнить в любом случае»**.

## Как пользоваться

### Click

Выбери интервал, тип ввода (мышь или клавиатура), кнопку и тип клика, позицию и число повторов. Нажми **Start** или клавишу старта и стопа. Работает и при свёрнутом окне.

### Macro

1. Создай макрос кнопкой **+**.
2. Добавь шаги вручную кнопкой **Add step** или нажми **Record steps** (по умолчанию F8), выполни действия и нажми ту же клавишу ещё раз.
3. Если включено **Record mouse movement**, записывается и движение мыши.
4. Выбери шаг движения, и справа появится редактор пути: время, точность и **Replace with straight line**.
5. Задай число повторов и, если нужно, свою клавишу запуска макроса.

Запись начинается только тогда, когда ты сам её запустил.

### Settings

Язык, тема, горячие клавиши, трей и автозапуск.

<details>
<summary>Где хранятся настройки</summary>

Настройки и макросы лежат в файле `%APPDATA%\Clickwright\settings.json`. Чтобы сбросить всё, закрой приложение и удали или переименуй этот файл.

</details>

## Сборка из исходников

Нужны Windows и [.NET SDK](https://dotnet.microsoft.com/download) 11.

```
git clone https://github.com/Lexxxxxxa/Clickwright.git
cd Clickwright
dotnet build
dotnet test
dotnet run --project src/Clickwright.App
```

<details>
<summary>Устройство проекта</summary>

| Проект | Что внутри |
|---|---|
| `Clickwright.Core` | Модель макросов, движки кликов и воспроизведения, редактор пути, отложенное сохранение. Не зависит от Windows, покрыт тестами |
| `Clickwright.Infrastructure` | Ввод, запись ввода, горячие клавиши и хранение настроек для Windows |
| `Clickwright.App` | Интерфейс на WPF (MVVM, CommunityToolkit.Mvvm), локализация, темы, трей |
| `Clickwright.Core.Tests` | Тесты на xUnit |

Релизы собирает GitHub Actions: по тегу `v*` собирается самодостаточный `Clickwright.exe` для win-x64 и выкладывается в Releases.

</details>

## Об этом проекте

Clickwright — учебный проект. Я сделал его, чтобы испытать себя в чистом коде и придерживаться хороших практик программирования так последовательно, как могу: небольшие сфокусированные типы, один тип на файл, ядро, не зависящее от Windows и интерфейса, юнит-тесты, небольшие pull request-ы и CI на каждое изменение.

Я уверен, что здесь есть ошибки и места, которые можно сделать лучше. Если ты что-то нашёл, пожалуйста, [создай issue](https://github.com/Lexxxxxxa/Clickwright/issues) и опиши проблему или свой совет. Я хочу исправить это сам, потому что смысл проекта в том, чтобы учиться и расти как разработчик, поэтому прошу сообщать о проблемах, а не присылать pull request-ы с исправлениями. Я открыт к критике и с радостью обсужу любое решение в коде. Заранее спасибо всем, кто найдёт на это время!

## Лицензия

[MIT](../LICENSE.txt) © 2026 Lexxxxxxa