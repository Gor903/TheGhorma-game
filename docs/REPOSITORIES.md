# The two repositories

| Repository | Holds |
| --- | --- |
| `Gor903/TheGhorma-game` (this one, called `Hidden` until 2026-12-30) | the code, tests, build workflows and the privacy page's source |
| `Gor903/TheGhorma` (public) | the privacy page, store pictures, and this repository as the `game` submodule |

Never create a new repository called `Gor903/Hidden`: GitHub sends the old links here only while that name is free.

**Edit the privacy page here**, in `docs/publishing/privacy/`. The `publish` workflow copies it
to `Gor903/TheGhorma` and moves the `game` submodule. Store pictures are kept only in `Gor903/TheGhorma`.

That needs a deploy key which can write to `Gor903/TheGhorma`: the public half added there with write
access, the private half stored here as the secret `PUBLIC_DEPLOY_KEY`. Without the secret the
workflow only warns.

## Where the old name stays

The package id `com.gor903.hidden`, the `HIDDEN_*` secrets, the `Hidden.*` code namespaces and the
`Hidden` menu in Unity keep the old name. Players never see them, except the package id in the store link.
