# DotNetRu 2.4.0 for iOS

The [App Store Connect record](https://appstoreconnect.apple.com/apps/1293895734) belongs to `com.pfedotovsky.dotnetru`.

## Release candidate

The [iOS draft](https://appstoreconnect.apple.com/apps/1293895734/distribution/ios/version/inflight) was prepared with build **1797082106** and [manual release](https://developer.apple.com/help/app-store-connect/manage-your-apps-availability/select-an-app-store-version-release-option/). It requires iOS 15 or later. Skip the earlier builds for this version. Build 1797074853 can crash on launch and 1797081501 clips rows on detail pages.

The English and Russian UI tests passed on an iPhone 17 simulator running iOS 26.5. They opened News, Meetups, a meetup schedule, a talk, a speaker profile and the speaker list.

## Product page copy

| App Store Connect field | English (US) | Russian |
| --- | --- | --- |
| Subtitle | [English subtitle](metadata/en-US/subtitle.txt) | [Russian subtitle](metadata/ru/subtitle.txt) |
| Description | [English description](metadata/en-US/description.txt) | [Russian description](metadata/ru/description.txt) |
| What's New | [English release notes](metadata/en-US/release_notes.txt) | [Russian release notes](metadata/ru/release_notes.txt) |
| Keywords | [English keywords](metadata/en-US/keywords.txt) | [Russian keywords](metadata/ru/keywords.txt) |

The draft includes the [review notes](metadata/review_notes.txt) and the links below. The app requires no account.

| Link | URL |
| --- | --- |
| Support | https://github.com/DotNetRu/App/issues |
| Marketing | https://dotnet.ru/ |
| Privacy policy | https://github.com/DotNetRu/App/blob/37a6af7d3acc546a749befe2f54162ff4b4354c2/docs/PRIVACY-iOS.md |

## iPhone screenshots

The [English](screenshots/en-US) and [Russian](screenshots/ru) sets show DotNetRu on iPhone 17 with iOS 26.5. The six **1206 × 2622** portrait screenshots for each language match the corresponding files in the medium Dynamic Island display slot in App Store Connect. Keep screenshots for other devices until replacements at the [required sizes](https://developer.apple.com/help/app-store-connect/reference/app-information/screenshot-specifications/) are available.

| English (US) | Russian |
| --- | --- |
| [Meetups](screenshots/en-US/01-meetups.png) | [Встречи](screenshots/ru/01-meetups.png) |
| [Meetup schedule](screenshots/en-US/02-schedule.png) | [Программа встречи](screenshots/ru/02-schedule.png) |
| [Talk and materials](screenshots/en-US/03-talk.png) | [Доклад и материалы](screenshots/ru/03-talk.png) |
| [Speaker profile](screenshots/en-US/04-profile.png) | [Профиль докладчика](screenshots/ru/04-profile.png) |
| [Speakers](screenshots/en-US/05-speakers.png) | [Докладчики](screenshots/ru/05-speakers.png) |
| [News](screenshots/en-US/06-news.png) | [Новости](screenshots/ru/06-news.png) |

## Before submission

- Review both localizations. Check the media manager for older screenshot sizes with obsolete content, including Twitter.
- Check the age rating answers against the read-only public VK feed. There is no in-app posting or chat.
- Review App Privacy and the linked policy, including third-party image delivery and hosting log retention. This version skips Microsoft App Center startup on iOS.
- Verify App Review contact details and test a physical device upgrade from the store version. Check News, offline Meetups and Speakers, external links, and calendar permissions.
