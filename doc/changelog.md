# Change log
This files contains a version history including all changes relevant for semantic Versioning...

*(it is automatically maintained using the ['KornSW-VersioningUtil'](https://github.com/KornSW/VersioningUtil))*




## Upcoming Changes

 - New Feature: `IPortfolioRepository` (where the portfolio designer reads and writes its files: list, read with version, create, save with version, rename, remove, pictures; the .NET counterpart of `DesignerStore` of the designer) with `DescriptionFile`, `DescriptionFileInfo`, `DescriptionFileKind` and `PortfolioRepositoryException`
 - New Feature (PortfolioHosting.Mvc): `FilePortfolioRepository` on a folder (same rules as the dev server of the designer: only JSON files, nothing outside the folder, versions against overwriting, removed files go to `.trash`) and `FilePortfolioService` (`IPortfolioService` on the same folder, read on every call: index of all `*.portfolio.json` with `applicationTitle` and `portfolioTags`, modules `{key}/module.json` or `{key}.module.json`)
 - New Feature: `portfolioTags` of a portfolio (C# `PortfolioTags`, js `portfolioTags`): tags for the portfolio index, which a portfolio chooser can filter by
 - New Feature: issue mode `OAUTH_IMPLICIT_FLOW` of `AuthTokenConfig` (js), as delivered by the UniversalBFF user management
 - Fix: the nuspec dependencies name SmartStandards.AuthTokenHandling 6.0.7 (the assemblies were already built against 6.x, the nuspec still said 3.0.4)
 - PortfolioHosting.Mvc (net8.0) uses the ASP.NET Core framework reference instead of Microsoft.AspNetCore.Mvc.Core 2.2.5
 - Tests on MSTest 4; js: TypeScript 5.9, tslint removed



## v 4.1.4
released **2026-11-06**, including:
 - Bumped AuthTokenHandling to 6.x
 - Point entry skill to UShell.Docs root skills



## v 4.1.3
released **2026-09-30**, including:
 - Packgae-Updates and Convenicnece-Method 'FromEmbeddedResFile'



## v 4.1.2
released **2026-06-18**, including:
 - Merge branch 'master' of https://github.com/ProjectUShell/UShell.PortfolioDescription
 - debugability



## v 4.1.1
released **2026-06-09**, including:
 - New revision without significant changes



## v 4.1.0
released **2026-05-29**, including:
 - **new Feature**: Moved targets from .net 6/8 to 8/10



## v 4.0.2
released **2026-03-06**, including:
 - Small name adjustments to some parameters



## v 4.0.1
released **2026-03-05**, including:
 - new revision without significant changes



## v 4.0.0
released **2025-10-29**, including:
 - **breaking Change**: new 'ApplicationScopeDefinition' (js)



## v 3.0.0
released **2025-09-05**, including:
 - **breaking Change**: Updated to AuthTokenHandling 4.x



## v 2.0.0
released **2025-09-03**, including:
 - **breaking Change**: new 'ApplicationScopeDefinition'



## v 1.1.2
released **2025-07-08**, including:
 - new revision without significant changes



## v 1.1.1
released **2025-06-30**, including:
 - new revision without significant changes



## v 1.1.0
released **2025-06-03**, including:
 - **new Feature**: added .NET 8 Target



## v 1.0.3
released **2025-05-29**, including:
 - added ServiceDescriptions and removed 461 targets



## v 1.0.2
released **2025-04-17**, including:
 - new revision without significant changes



## v 1.0.1
released **2025-04-09**, including:
 - added convenience for Fluent creation of PortfolioDesciptions (.net)



## v 1.0.0
released **2024-12-16**, including:
 - updated to SmartStandards.AuthTokenHandling 3.0.0 (**MVP**-state is now reached)

## v 0.3.8
released **2024-10-28**, including:
 - new revision without significant changes



## v 0.3.7
released **2024-09-25**, including:
 - new revision without significant changes



## v 0.3.6
released **2024-09-25**, including:
 - new revision without significant changes



## v 0.3.5
released **2024-09-21**, including:
 - new revision without significant changes



## v 0.3.4
released **2024-09-21**, including:
 - new revision without significant changes



## v 0.3.3
released **2024-09-21**, including:
 - new revision without significant changes



## v 0.3.2
released **2024-09-19**, including:
 - extended ApplicationScope to ApplicationScopeEntry



## v 0.3.1
released **2024-07-02**, including:
 - added code comment for 'runtimeTagsFromTokenScope'
 - added convenience for Fluent creation of PortfolioDesciptions (.net)
 - Fixed Typo 'AnonymouseAccess'



## v 0.3.0
released **2024-04-26**, including:
 - **new Feature**: added Controller-Base for PortfolioHosting



## v 0.2.12
released **2024-04-17**, including:
 - new revision without significant changes



## v 0.2.11
released **2024-04-17**, including:
 - new revision without significant changes



## v 0.2.10
released **2024-04-17**, including:
 - new revision without significant changes



## v 0.2.9
released **2023-11-29**, including:
 - new revision without significant changes



## v 0.2.8
released **2023-11-15**, including:
 - new revision without significant changes



## v 0.2.7
released **2023-11-14**, including:
 - new revision without significant changes



## v 0.2.6
released **2023-11-14**, including:
 - new revision without significant changes



## v 0.2.5
released **2023-11-13**, including:
 - new revision without significant changes



## v 0.2.4
released **2023-11-10**, including:
 - prepared .NET Solution



## v 0.2.3
released **2023-10-06**, including:
 - fix missing type initializer



## v 0.2.2
released **2023-09-11**, including:
 - new revision without significant changes



## v 0.2.1
released **2023-08-14**, including:
 - reorganized solution structure and added Versioning / change log



## v 0.2.0
released **2023-06-26**, including:
 - last version before change log was added



