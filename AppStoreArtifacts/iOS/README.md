# DotNetRu 2.4.0 for iOS

The [App Store Connect record](https://appstoreconnect.apple.com/apps/1293895734) belongs to `com.pfedotovsky.dotnetru`. Select **manual release** so the publisher decides when it goes live after approval.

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

## Before submission

- Confirm the selected build is **2.4.0 (1797081501)** and the release option is manual. Skip build 1797074853, which can crash on launch.
- Review both localizations. Check the media manager for older screenshot sizes with obsolete content, including Twitter.
- Check the age rating answers against the read-only public VK feed. There is no in-app posting or chat.
- Review App Privacy and the linked policy, including third-party image delivery and hosting log retention. This version skips Microsoft App Center startup on iOS.
- Verify App Review contact details and test a physical device upgrade from the store version. Check News, offline Meetups and Speakers, external links, and calendar permissions.
