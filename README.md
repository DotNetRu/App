# DotNetRu App

Официальное приложение русскоязычных DotNetRu юзер-групп.

С его помощью вы сможете
- Быть в курсе последних событий
- Просматривать полный архив всех событий DotNetRu
- Смотреть видеозаписи докладов

Сделано командой [DotNetRu](http://dotnet.ru)

<a href="https://play.google.com/store/apps/details?id=com.dotnetru.droid" target="_blank"><img alt="Get it on Google Play" src="https://imgur.com/YQzmZi9.png" width="153" height="46"></a> <a href="https://itunes.apple.com/us/app/dotnetru/id1293895734?ls=1&mt=8" target="_blank"><img src="https://imgur.com/GdGqPMY.png" width="135" height="40"></a>

## Скриншоты
![ios_news](https://is3-ssl.mzstatic.com/image/thumb/Purple118/v4/12/10/1f/12101f51-09cd-a6ac-9e9c-b8f237604634/source/230x0w.png) ![android_news](https://lh3.googleusercontent.com/r99Q2BiavXCV01A5SBiExR-JB8rNiL6q4-yIRDhoslvGoB2ISg8O3X1mT2PmpWmP=h409)

![ios_speakers](https://is5-ssl.mzstatic.com/image/thumb/Purple118/v4/a7/64/5f/a7645fb3-77a5-6105-31b0-5e8c3275ac8a/source/230x0w.png) ![android_spealers](https://lh3.googleusercontent.com/KBKf_B589k1Hffbb9lxY4yOYWopneQ0K-ykzVPs3VtNOPHZP-IqMzfWx6Rb87ZP37w=h409)

![ios_meetups](https://is3-ssl.mzstatic.com/image/thumb/Purple128/v4/56/d6/0a/56d60aa2-8175-3f14-4e8b-12469b968090/source/230x0w.png) ![android_meetups](https://lh3.googleusercontent.com/YbW7QEbM-cSIjS6XYs9IsffkvtSJr665PVL8N_GdoRDUQpG1CllRuEsqY3LhsebWxlA=h409)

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
