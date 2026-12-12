# DotNetRu 2.4.0 for iOS

The [App Store Connect record](https://appstoreconnect.apple.com/apps/1293895734) belongs to `com.pfedotovsky.dotnetru`.

## Set up the draft

1. In Distribution, open the iOS draft. If it still reads 2.3.1, change **Version** to **2.4.0** and save.
2. Under Build, select **1797082106**. Skip 1797074853, which can crash on launch, and 1797081501, which clips rows on detail pages.
3. Under App Store Version Release, select [Manually release this version](https://developer.apple.com/help/app-store-connect/manage-your-apps-availability/select-an-app-store-version-release-option/) and save.
4. Apply the localized copy below. Review the privacy policy before replacing the old Azure URL in App Privacy.

## Product page copy

| App Store Connect field | English (US) | Russian |
| --- | --- | --- |
| Subtitle | [English subtitle](metadata/en-US/subtitle.txt) | [Russian subtitle](metadata/ru/subtitle.txt) |
| Description | [English description](metadata/en-US/description.txt) | [Russian description](metadata/ru/description.txt) |
| What's New | [English release notes](metadata/en-US/release_notes.txt) | [Russian release notes](metadata/ru/release_notes.txt) |
| Keywords | [English keywords](metadata/en-US/keywords.txt) | [Russian keywords](metadata/ru/keywords.txt) |

Use the [review notes](metadata/review_notes.txt) in the Notes field under App Review Information. The app requires no account.

| Link | URL |
| --- | --- |
| Support | https://github.com/DotNetRu/App/issues |
| Marketing | https://dotnet.ru/ |
| Privacy policy | https://github.com/DotNetRu/App/blob/37a6af7d3acc546a749befe2f54162ff4b4354c2/docs/PRIVACY-iOS.md |

## iPhone screenshots

The [English](screenshots/en-US) and [Russian](screenshots/ru) sets show DotNetRu on iPhone 17 with iOS 26.5. In Media Manager, use the **1206 × 2622** portrait slot for each localization. These screenshots cover the medium Dynamic Island display. Keep the large iPhone and iPad sets in place until you have replacements at the [required sizes](https://developer.apple.com/help/app-store-connect/reference/app-information/screenshot-specifications/).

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
