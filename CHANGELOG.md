# [1.3.0](https://github.com/DiiageCUCDB/DI2-P2-P3-E2-OCID-API/compare/v1.2.0...v1.3.0) (2026-12-15)


### Bug Fixes

* auth ([13feb06](https://github.com/DiiageCUCDB/DI2-P2-P3-E2-OCID-API/commit/13feb06c8055527e76062068c458cc32b8c2e538))
* bind the mfaToken signing key through options ([e08dad8](https://github.com/DiiageCUCDB/DI2-P2-P3-E2-OCID-API/commit/e08dad87ec838909f340bad4948c437c6f7016dd))
* check the TOTP code on 2FA verify and test the 2FA flow ([4725eee](https://github.com/DiiageCUCDB/DI2-P2-P3-E2-OCID-API/commit/4725eee3db1811274801c3218da0c26d1f563d38))
* code issues ([0ee4fb7](https://github.com/DiiageCUCDB/DI2-P2-P3-E2-OCID-API/commit/0ee4fb76ef35f4080496682755d386e48a7bb9fb))
* complete external provider sign-in and account linking ([d41b1eb](https://github.com/DiiageCUCDB/DI2-P2-P3-E2-OCID-API/commit/d41b1eb78fbcdb15e06b0a63bd21d0fc02ae4bde))
* let Mfa2 own the LockedUntil column and set the console client id ([43a2740](https://github.com/DiiageCUCDB/DI2-P2-P3-E2-OCID-API/commit/43a27404cdaf84f6f7e8b3d90bce5dffc8d3fe9c))
* put validation attributes on passkey request parameters ([2d001f6](https://github.com/DiiageCUCDB/DI2-P2-P3-E2-OCID-API/commit/2d001f670d9bfd96251cda3cc8027f853d58f285))
* redirect external auth flows to account security ([41d12d8](https://github.com/DiiageCUCDB/DI2-P2-P3-E2-OCID-API/commit/41d12d8a4ddc47290ede4ba1e44867d4c1e16fb9))


### Features

* add a logout endpoint that closes the session ([170b341](https://github.com/DiiageCUCDB/DI2-P2-P3-E2-OCID-API/commit/170b341edbe66218bef9456170875d5ac66e9832))
* add external provider sign-in and account linking ([ab0a5dd](https://github.com/DiiageCUCDB/DI2-P2-P3-E2-OCID-API/commit/ab0a5ddbcce8ae33ef26dbebb1b1cb828807cfda))
* add JWT authentication and scope authorization ([c4d569c](https://github.com/DiiageCUCDB/DI2-P2-P3-E2-OCID-API/commit/c4d569c4de44ad9e6fe8466444da067552b5c5d1))
* add JWT token creation helper ([f427ae0](https://github.com/DiiageCUCDB/DI2-P2-P3-E2-OCID-API/commit/f427ae0837846e9a2561b8236c028fa7f842c5b8))
* add method documentation for authentication interfaces and services ([61cbe57](https://github.com/DiiageCUCDB/DI2-P2-P3-E2-OCID-API/commit/61cbe574e0c407d561b4bcff96f7ec0b96b2f18e))
* add passkey (WebAuthn) registration and sign-in ([e70716f](https://github.com/DiiageCUCDB/DI2-P2-P3-E2-OCID-API/commit/e70716f2b228708979bb444745868d84a518519b))
* expand current user profile endpoints ([12ceb01](https://github.com/DiiageCUCDB/DI2-P2-P3-E2-OCID-API/commit/12ceb01b1ef57d9c87fe23e613d539a82e642550))
* manage user roles and update user scopes ([cde443f](https://github.com/DiiageCUCDB/DI2-P2-P3-E2-OCID-API/commit/cde443f19125360a528444c6badf3ac3e7ee60cd))
* move current user endpoints to account ([711ecb8](https://github.com/DiiageCUCDB/DI2-P2-P3-E2-OCID-API/commit/711ecb8a1d27ca4a12ce01b739e37b423fbb0277))
* scaffold authentication services ([3e11ef4](https://github.com/DiiageCUCDB/DI2-P2-P3-E2-OCID-API/commit/3e11ef49f223e57541fdb05f36c29daf9da8a9e0))
* scaffold current user endpoint ([f34c70e](https://github.com/DiiageCUCDB/DI2-P2-P3-E2-OCID-API/commit/f34c70e11c71878e62288488f68199112f151550))
* scaffold current user endpoint ([b7199a7](https://github.com/DiiageCUCDB/DI2-P2-P3-E2-OCID-API/commit/b7199a7d2a87ebb3e787c13620beb656e5100015))
* update users and configure seeded OAuth app ([0500b18](https://github.com/DiiageCUCDB/DI2-P2-P3-E2-OCID-API/commit/0500b18e5113e9bcfa236ae63baf9dfdf625a5c0))
* use a passkey as the second factor ([65e713f](https://github.com/DiiageCUCDB/DI2-P2-P3-E2-OCID-API/commit/65e713fe5b0f3160f2b2ae56249ffe5c35177ec9))

# [1.2.0](https://github.com/DiiageCUCDB/DI2-P2-P3-E2-OCID-API/compare/v1.1.1...v1.2.0) (2026-12-08)


### Features

* configure OpenAPI server URLs ([dc87415](https://github.com/DiiageCUCDB/DI2-P2-P3-E2-OCID-API/commit/dc8741567fb0f67df4936a5d8ee3ebeeb3b7067e))

## [1.1.1](https://github.com/DiiageCUCDB/DI2-P2-P3-E2-OCID-API/compare/v1.1.0...v1.1.1) (2026-12-08)


### Bug Fixes

* correct project file copy for OCID.Redis in Dockerfile ([018fe19](https://github.com/DiiageCUCDB/DI2-P2-P3-E2-OCID-API/commit/018fe19dc76c952daa224afb4387093ca8713a36))

# [1.1.0](https://github.com/DiiageCUCDB/DI2-P2-P3-E2-OCID-API/compare/v1.0.1...v1.1.0) (2026-12-08)


### Bug Fixes

* **applications:** only map real concurrency and duplicate-link races to 409 on update ([e8a9585](https://github.com/DiiageCUCDB/DI2-P2-P3-E2-OCID-API/commit/e8a95856cb1c8cec0311b742dce746bb075a16d9))
* **applications:** retry a duplicate scope link only when every added scope still exists ([854efe3](https://github.com/DiiageCUCDB/DI2-P2-P3-E2-OCID-API/commit/854efe38a9697771cd2e3ed024989720e64c5bf0))
* **applications:** retry only on a provider-confirmed duplicate key on ApplicationScopes ([7cf033e](https://github.com/DiiageCUCDB/DI2-P2-P3-E2-OCID-API/commit/7cf033e2439d6141790cecc551f586b5fceed65c))
* **applications:** return 409 when update retries are exhausted, 404 if deleted after save ([ff73f5c](https://github.com/DiiageCUCDB/DI2-P2-P3-E2-OCID-API/commit/ff73f5c108fd9f7c6105d7a697fc1fa04da74f62))
* build missing messaging ([16d5d1f](https://github.com/DiiageCUCDB/DI2-P2-P3-E2-OCID-API/commit/16d5d1f6981f6d364b0fedf643e4f2dc4efbc239))
* build missing messaging ([b337dce](https://github.com/DiiageCUCDB/DI2-P2-P3-E2-OCID-API/commit/b337dce078d2f8fff9418796b539ae4860d9741f))
* env ([240a87e](https://github.com/DiiageCUCDB/DI2-P2-P3-E2-OCID-API/commit/240a87e56d772d962101ed7f7a5c242a0e786daa))
* fix user's tests ([598d781](https://github.com/DiiageCUCDB/DI2-P2-P3-E2-OCID-API/commit/598d7818a4e308ef8c15eb1ed48e02ca13cdda26))
* launch ([594152f](https://github.com/DiiageCUCDB/DI2-P2-P3-E2-OCID-API/commit/594152f9d87fc8b5ab0f52754bd0e151f5a31787))
* logs ([d4c7e5b](https://github.com/DiiageCUCDB/DI2-P2-P3-E2-OCID-API/commit/d4c7e5be3a8443af4b4c18d47d3c47b9d571b76f))
* nlog ([67c21f5](https://github.com/DiiageCUCDB/DI2-P2-P3-E2-OCID-API/commit/67c21f52831b39b67f5c01967b6dc0d85e92c3aa))
* **PageQuery:** constructor parameters now match the property types ([8f76ab4](https://github.com/DiiageCUCDB/DI2-P2-P3-E2-OCID-API/commit/8f76ab4974eaa94c2dcd7c6339f43b187d8e0c37))
* revert workflows like main ([9294109](https://github.com/DiiageCUCDB/DI2-P2-P3-E2-OCID-API/commit/9294109d98a51b839f77ef8394f0d2e4f717afe2))
* security issue duplicate and race condition ([a9011b4](https://github.com/DiiageCUCDB/DI2-P2-P3-E2-OCID-API/commit/a9011b4e68387dd86ad13ab1541de42b015d2d37))
* testing exception ([8c590a2](https://github.com/DiiageCUCDB/DI2-P2-P3-E2-OCID-API/commit/8c590a22b59ce5e1e1c31e128376b41d2c9f77cd))


### Features

* add Application CRUD with scopes, redirect URIs and client secrets ([ecfdb8e](https://github.com/DiiageCUCDB/DI2-P2-P3-E2-OCID-API/commit/ecfdb8ea088c024df176555643f50321d667fbbf))
* add audit log querying and retrieval ([ccf5e18](https://github.com/DiiageCUCDB/DI2-P2-P3-E2-OCID-API/commit/ccf5e182ac1e7f4e2d6bce26c5363bf7bed444b1))
* add audit log querying and retrieval ([9f85046](https://github.com/DiiageCUCDB/DI2-P2-P3-E2-OCID-API/commit/9f85046d7a7221939f3e46314c0b00dd6200a2e9))
* add configurable rate limiting ([e204b1e](https://github.com/DiiageCUCDB/DI2-P2-P3-E2-OCID-API/commit/e204b1ed3d3219a069d072004682e5dfbf75e463))
* add configurable rate limiting ([6f1b348](https://github.com/DiiageCUCDB/DI2-P2-P3-E2-OCID-API/commit/6f1b348560055e9450391ed90b7a6618ec70270f))
* add log querying and retrieval ([a7d4074](https://github.com/DiiageCUCDB/DI2-P2-P3-E2-OCID-API/commit/a7d4074beed225c9609d153a9386c0fbc42cfefb))
* add log querying and retrieval ([4ac2dd5](https://github.com/DiiageCUCDB/DI2-P2-P3-E2-OCID-API/commit/4ac2dd5b43e502ea8d6b71aef86b08d5eff27898))
* added db schema ([306a019](https://github.com/DiiageCUCDB/DI2-P2-P3-E2-OCID-API/commit/306a0193c659356e78419a60d35db5d51475b394))
* added dto query ([50567c0](https://github.com/DiiageCUCDB/DI2-P2-P3-E2-OCID-API/commit/50567c04b5748cbcdb45d4f471a38da502d12eeb))
* configure frontend CORS origins ([b80f3e4](https://github.com/DiiageCUCDB/DI2-P2-P3-E2-OCID-API/commit/b80f3e4540e236525b575319f1984894d5e1b1e6))
* configure frontend CORS origins ([6f0cdc4](https://github.com/DiiageCUCDB/DI2-P2-P3-E2-OCID-API/commit/6f0cdc4fcf7a6df5a06847d3f59add81e314f349))
* init database ([68a417c](https://github.com/DiiageCUCDB/DI2-P2-P3-E2-OCID-API/commit/68a417cd6aca7652c303b98c5bbe29d956e28680))
* init redis client ([64e395a](https://github.com/DiiageCUCDB/DI2-P2-P3-E2-OCID-API/commit/64e395a47e3dc8f33382276c4d38fc55bf968122))
* init redis client ([c77419d](https://github.com/DiiageCUCDB/DI2-P2-P3-E2-OCID-API/commit/c77419dd698d867f43f0a53edccd68637800f8f1))
* IRoleRepository / RoleRepository (Infrastructure). ([3e6e0f4](https://github.com/DiiageCUCDB/DI2-P2-P3-E2-OCID-API/commit/3e6e0f47364f32de6d2ce8cbd859e0e3e233aa73))
* logger ([1ab08d7](https://github.com/DiiageCUCDB/DI2-P2-P3-E2-OCID-API/commit/1ab08d7d5f53b212c4133fa6ab7b9aac9a293fbb))
* RoleDto and SaveRoleRequest DTOs (Domain); scopes are referenced by name. ([4eb837c](https://github.com/DiiageCUCDB/DI2-P2-P3-E2-OCID-API/commit/4eb837c629c3c84da3bcbce85c62d0c3b59c1bee))
* RolesController extends BaseController: ([f363e46](https://github.com/DiiageCUCDB/DI2-P2-P3-E2-OCID-API/commit/f363e46c82d058a951279fc7b7457b81d8754312))
* RoleService / IRoleService (Application) with a ServiceResult mapped to ([1c17fe7](https://github.com/DiiageCUCDB/DI2-P2-P3-E2-OCID-API/commit/1c17fe729200b3b3f2911a2d398408045d888e8e))
* seed ([e7c857b](https://github.com/DiiageCUCDB/DI2-P2-P3-E2-OCID-API/commit/e7c857bde98e54ea21c7db3e1438986b61554258))
* Tests: RoleService (Application.Tests), controller and a real QUERY ([5a8d6dc](https://github.com/DiiageCUCDB/DI2-P2-P3-E2-OCID-API/commit/5a8d6dcf3b304ba14400d8c740944d1e49508d11))

## [1.0.1](https://github.com/DiiageCUCDB/DI2-P2-P3-E2-OCID-API/compare/v1.0.0...v1.0.1) (2026-12-02)


### Bug Fixes

* cicd azure ([09bb171](https://github.com/DiiageCUCDB/DI2-P2-P3-E2-OCID-API/commit/09bb1714d3c5f68a16073430c4ae51a4a5da800f))
* pipeline ([a3e5653](https://github.com/DiiageCUCDB/DI2-P2-P3-E2-OCID-API/commit/a3e5653a0efb33526c77e12d2a6c067ce2ab69c9))

## [1.0.1](https://github.com/DiiageCUCDB/DI2-P2-P3-E2-OCID-API/compare/v1.0.0...v1.0.1) (2026-11-20)


### Bug Fixes

* cicd azure ([09bb171](https://github.com/DiiageCUCDB/DI2-P2-P3-E2-OCID-API/commit/09bb1714d3c5f68a16073430c4ae51a4a5da800f))

# 1.0.0 (2026-11-20)


### Bug Fixes

* comment ([81f2a89](https://github.com/DiiageCUCDB/DI2-P2-P3-E2-OCID-API/commit/81f2a89f0313c596cdfbf4196cd98a46275c469a))
* dotnet runtime ([5a2b84b](https://github.com/DiiageCUCDB/DI2-P2-P3-E2-OCID-API/commit/5a2b84b095853441b1020b2e705f0b201fb3f724))
* dotnet runtime ([aefd82a](https://github.com/DiiageCUCDB/DI2-P2-P3-E2-OCID-API/commit/aefd82a718f406cfbeaf0d95fa3b3898a58d759f))


### Features

* cicd publish ([479128e](https://github.com/DiiageCUCDB/DI2-P2-P3-E2-OCID-API/commit/479128eb19e1c1aa93bed8578d4f0c843880bcf5))
* cicd test ([a00b94c](https://github.com/DiiageCUCDB/DI2-P2-P3-E2-OCID-API/commit/a00b94c3c29657132011723f3418cb5fb926986a))
* compose.test to help ([59707d4](https://github.com/DiiageCUCDB/DI2-P2-P3-E2-OCID-API/commit/59707d408691600ab47beaa4b37362a1ea677731))
* deploy azure ([3718314](https://github.com/DiiageCUCDB/DI2-P2-P3-E2-OCID-API/commit/3718314cff5cd576bed5ad7fbfadb4c6031cb958))
* init ([074125f](https://github.com/DiiageCUCDB/DI2-P2-P3-E2-OCID-API/commit/074125f427f2b1590a141437d2873ba854df14db))
* init cicd sonar ([9ee9d81](https://github.com/DiiageCUCDB/DI2-P2-P3-E2-OCID-API/commit/9ee9d81a9af6f067141b1f0ee197a3208acf466d))
* **logging:** add NLog configuration ([1fe48ed](https://github.com/DiiageCUCDB/DI2-P2-P3-E2-OCID-API/commit/1fe48ed530700c5cb208940ec6137c0333b08c51))
