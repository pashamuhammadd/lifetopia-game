# Lifetopia World - Web build and Cloudflare Pages deployment settings.
# Used by Tools/Build-Web.ps1, Tools/Verify-WebBuild.ps1 and Tools/Deploy-Web.ps1.
# No secrets here: Wrangler keeps its login outside the repository (wrangler login).
@{
    # Unity (must match ProjectSettings/ProjectVersion.txt). Override the path with $env:LIFETOPIA_UNITY_PATH.
    UnityVersion     = '6000.3.29f1'
    UnityPath        = 'C:\Program Files\Unity\Hub\Editor\6000.3.29f1\Editor\Unity.exe'
    BuildProfile     = 'Assets/_Lifetopia/Settings/BuildProfiles/Web.asset'

    # Variant 'Local'  = GameplayPrototype with local (unpublished) artwork. Never in the public repo.
    # Variant 'Public' = FirstPlayable greybox placeholder scene that the public repository can build.
    LocalScene       = 'Assets/_Lifetopia/Scenes/GameplayPrototype.unity'
    PublicScene      = 'Assets/_Lifetopia/Scenes/FirstPlayable.unity'
    # Extra scenes loaded at runtime by name (Public variant; the Local variant uses the build profile list).
    PublicExtraScenes = @('Assets/_Lifetopia/Scenes/HomeInterior.unity')

    # Build output (Builds/ is ignored by Git).
    BuildRoot        = 'Builds/Web'
    MinFreeMemoryGB  = 1.5

    # Version information shown on the loading screen (version.json).
    # The channel (Release / Development) is read from the build profile (m_Development), not set here.
    GameVersion      = '0.3.8'
    Milestone        = 'M3.8-D'

    # Build traceability (version.json "source"). Build inputs compared with the HEAD commit:
    SourcePaths      = @('Assets', 'Packages', 'ProjectSettings')
    # Tracked files that intentionally differ on this machine (recorded with SHA-256, not counted as dirty source).
    # Web.asset: local profile lists the local-only GameplayPrototype scene (never staged; see HANDOVER.md).
    LocalOverrideFiles = @('Assets/_Lifetopia/Settings/BuildProfiles/Web.asset')

    # Cloudflare Pages (existing project; the scripts never create projects or change domains).
    PagesProject     = 'lifetopia-play'
    ProductionBranch = 'main'
    PreviewBranch    = 'preview'
    ProductionUrls   = @('https://play.lifetopiaworld.io', 'https://lifetopia-play.pages.dev')

    # Cloudflare Pages Free limits: 25 MiB per file, 20,000 files per deployment.
    MaxFileBytes     = 26214400
    MaxFileCount     = 20000

    # Audio distribution guard (M3.8-C). Local builds record every audio file (path + SHA-256) in version.json.
    # Deploy-Web.ps1 uploads audio only when every file is CLEARED in the licence register AND the founder
    # approved that exact audio fingerprint (-AudioApproved). The scripts never write the register.
    AudioSourceRoot      = 'Assets/_Lifetopia/Audio'
    AudioLicenseRegister = 'Tools/AudioLicenseRegister.json'
    # Builds without an audio record made on/after this time may contain audio and are refused.
    AudioGuardSince      = '2026-12-06T16:00:00Z'
}
