# DotNetRu App

Официальное приложение русскоязычных DotNetRu юзер-групп.

С его помощью вы сможете
- Быть в курсе последних событий
- Просматривать полный архив всех событий DotNetRu
- Смотреть видеозаписи докладов

Сделано командой [DotNetRu](http://dotnet.ru)

<a href="https://play.google.com/store/apps/details?id=com.dotnetru.droid" target="_blank"><img alt="Get it on Google Play" src="https://imgur.com/YQzmZi9.png" width="153" height="46"></a> <a href="https://itunes.apple.com/us/app/dotnetru/id1293895734?ls=1&mt=8" target="_blank"><img src="https://imgur.com/GdGqPMY.png" width="135" height="40"></a>

## Скриншоты

Встреча SpbDotNet №119 в приложении на .NET MAUI 11. Расписание, описания докладов и карточки спикеров доступны без подключения к сети.

| Android | iOS |
| --- | --- |
| <img src="docs/maui-screenshots/android-meetup.png" alt="Встреча на Pixel 5 в авиарежиме" width="260"> | <img src="docs/maui-screenshots/ios-meetup-live.png" alt="Встреча на iPhone 17" width="260"> |

[Другие экраны и результаты проверки](docs/MAUI-VERIFICATION.md#captured-archive-navigation)

## Поддерживаемые устройства

* iPhone и iPad с iOS 15 и новее
* Android 7.0 (API 24) и новее

## Как собрать приложение

Общий проект [DotNetRu.App](DotNetRu.App) использует .NET MAUI 11. Страницы и модели представления находятся в [DotNetRu.Clients.UI](DotNetRu.Clients.UI). Для локальной сборки откройте `DotNetRuApp.sln` и следуйте [инструкции по установке SDK и запуску тестов](Tools/MAUI.md). Для запуска на устройстве см. [Android](Tools/Android-local.md) и [iOS](Tools/iOS-local.md).

Архив встреч входит в приложение. [Руководство по проекту](docs/PROJECT.md) описывает структуру клиента и серверных проектов. [Инструкция по обновлению архива](Tools/ArchiveExport/README.md) нужна только при изменении исходных данных.

## Как сделать pull request
[Инструкция](https://help.github.com/articles/creating-a-pull-request-from-a-fork/) от гитхаба (английский), [статья](https://rustycrate.ru/руководства/2016/03/07/contributing.html) на русском. Мы придерживаемся [`gitflow`](http://nvie.com/posts/a-successful-git-branching-model/) ([перевод](https://habrahabr.ru/post/106912/)), поэтому направьте `pull request` в ветку `develop`, указав в описании сделанные Вами изменения

## Как оформить баг (вопрос, фичу)
Для этого воспользуйтесь разделом [`Issues`](https://github.com/DotNetRu/App/issues), нажмите [`New issue`](https://github.com/DotNetRu/App/issues/new) и заполните необходимые поля

## Чем помочь
Вы можете выбрать любую из задач по своему желанию и возможностям из раздела [`Issues`](https://github.com/DotNetRu/App/issues). В первую очередь стоит смотреть на <kbd>[help wanted](https://github.com/DotNetRu/App/issues?q=is%3Aissue+is%3Aopen+label%3A%22help+wanted%22)</kbd> и на <kbd>[good first issue](https://github.com/DotNetRu/App/issues?q=is%3Aissue+is%3Aopen+label%3A%22good+first+issue%22)</kbd>
