# Development skills

[Plan](../PLAN.md) · [Engineering](engineering.md) · [Experience](experience.md)

## Required workflow

| Skill | When to use it | What should come out of it |
|---|---|---|
| `$codebase-design` | Before designing capture, session, advice and storage, and when a change spreads across callers | A small interface for each deep module. Keep GSI parsing and screen recognition inside capture. Test source conflicts through the session interface. Run fixtures and real input through the same seam. Apply the deletion test before adding a wrapper. |
| `$ponytail:ponytail` | During every implementation and dependency review | The smallest complete change with validation, tests and an explicit limitation where one exists. Start with full snapshots, one companion process and deterministic local advice. |
| `$impeccable` | Before native screen design, during implementation and before release | Start from [PRODUCT.md](../PRODUCT.md). Shape the live screen and onboarding, compare design directions on devices, record DESIGN.md and review typography, contrast, motion, accessibility and interruption states. Audit and polish on both phones and Windows. |
| `$find-skills` | At project setup and before a major platform, packaging or design milestone | Repeat targeted discovery, verify the upstream publisher and current skill name, inspect instructions, and select only relevant skills. |

These are development aids. No agent skill or skills CLI belongs in the shipped application. No additional skills were installed during planning.

## Discovery results

The following shortlist comes from `npx skills find` queries on 27 December 2026 for Expo, React Native, mobile UI, iOS and Android design, animation, project structure, routing, deployment, workflows, Windows desktop, WinUI, WPF, Fluent design and .NET. Counts are approximate CLI install indicators at search time. They change and are not quality ratings. Search results can reflect obsolete names. The [Expo repository](https://github.com/expo/skills/tree/main/plugins/expo/skills) and [Microsoft catalog](https://github.com/microsoft/win-dev-skills) take precedence over index listings.

### Mobile design and implementation

| Candidate | Installs | Best use |
|---|---:|---|
| [Expo native UI](https://skills.sh/expo/skills/expo-native-ui) | 49.3k | **Start here** for native navigation, sheets, layout, gestures and platform behavior. |
| [Expo design system](https://skills.sh/expo/skills/expo-design-system) | 30.1k | **Start here** for design tokens, typography and cross-platform consistency alongside Impeccable. |
| [Expo UI](https://skills.sh/expo/skills/expo-ui) | 46.3k | Evaluate native SwiftUI and Compose controls when a specific interaction needs them. |
| [React Native skills by Vercel](https://skills.sh/vercel-labs/agent-skills/vercel-react-native-skills) | 323.4k | React Native navigation, rendering performance, lists and image loading. |
| [React Native best practices by Callstack](https://skills.sh/callstackincubator/agent-skills/react-native-best-practices) | 36.8k | Profile unnecessary renders, bridge traffic and longer live sessions. |
| [Mobile iOS design](https://skills.sh/wshobson/agents/mobile-ios-design) and [Mobile Android design](https://skills.sh/wshobson/agents/mobile-android-design) | 26.8k / 29.2k | Targeted platform-specific reviews of navigation, system controls and accessibility. |
| [Animate Expo](https://skills.sh/emilkowalski/skills/animate-expo) and [Expo animation](https://skills.sh/expo/skills/expo-animation) | 261.8k / 28.7k | Choose one for motion review after the static hierarchy works. Apply reduced motion and interruption tests. |
| [Expo dev client](https://skills.sh/expo/skills/expo-dev-client) and [Expo module](https://skills.sh/expo/skills/expo-module) | 85.4k / 58.2k | **Phase 0** physical-device builds, Bonjour, Android discovery and native transport. |
| [Expo project structure](https://skills.sh/expo/skills/expo-project-structure) and [Expo data fetching](https://skills.sh/expo/skills/expo-data-fetching) | 34.1k / 42.6k | Simple navigation structure, offline pack refresh and failure handling. |
| [EAS workflows](https://skills.sh/expo/skills/eas-workflows) and [EAS app stores](https://skills.sh/expo/skills/eas-app-stores) | 33.3k / 35.6k | Optional build automation, signing and submission at release time. |

Older search results included `building-native-ui`, `native-data-fetching`, `expo-deployment` and `expo-cicd-workflows`. The current upstream tree exposed the Expo and EAS names above. Avoid installing both generations.

### Windows design and implementation

| Candidate | Installs | Best use |
|---|---:|---|
| [OpenAI WinUI App](https://skills.sh/openai/skills/winui-app) | 4k | **Start here** for WinUI 3 setup, native app structure, Windows user experience and verification. |
| [Microsoft WinUI design](https://github.com/microsoft/winappCli/tree/main/plugins/winui/agent-plugin/skills/winui-design) | 263 under the former listing | First-party design guidance for onboarding, settings, accessible controls and Windows conventions. |
| [Microsoft WinUI workflow, UI testing, code review and packaging](https://github.com/microsoft/winappCli/tree/main/plugins/winui/agent-plugin/skills) | Around 200 each for several earlier listings | Apply selectively for scaffolding, keyboard flow, UI Automation and release checks. Use the [current plugin instructions](https://learn.microsoft.com/en-us/windows/apps/develop/ai-assisted/winui-agent-plugin). |
| [WinApp CLI](https://skills.sh/github/awesome-copilot/winapp-cli) | 8.4k | Packaging and app identity if using the WinApp CLI workflow. Check the [maintained source](https://github.com/microsoft/winappCli/tree/main/plugins/winapp) first. |
| [.NET best practices](https://skills.sh/github/awesome-copilot/dotnet-best-practices) | 17k | Review async cancellation, serialization, errors and resource lifetime. |
| [.NET performance analysis](https://skills.sh/dotnet/skills/analyzing-dotnet-performance) | 8.4k | Profile helper CPU, allocations and idle overhead during a sustained game. |
| [WPF best practices](https://skills.sh/jcurbelo/skills/wpf-best-practices) | 752 | Alternative only if the Windows prototype establishes a reason to choose WPF. |

Microsoft's [changelog](https://github.com/microsoft/win-dev-skills/blob/main/CHANGELOG.md) and repository listing show that WinUI skills moved to `microsoft/winappCli`. Avoid using a stale install path just because it ranks in search.

### Selective installation during development

Review the source and list the currently available names first. Install only the skill needed for the immediate task. Choose the project scope where appropriate. Example commands for the first milestones follow.

```sh
npx skills find "expo design"
npx skills find "winui"
npx skills add expo/skills --list
npx skills add expo/skills --skill expo-dev-client
npx skills add expo/skills --skill expo-native-ui
npx skills add expo/skills --skill expo-design-system
npx skills add openai/skills --skill winui-app
npx skills add microsoft/winappCli --list
```

For another indexed result use `npx skills add <owner/repo> --skill <published-name>`. Confirm the exact name against the upstream list. For a plugin with a dedicated installation workflow, follow its publisher's instructions. Review revisions and licenses before committing any project-level installation. Avoid installing overlapping packs by default.
