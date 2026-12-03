# Adventurers' Guild local setup

## Database

The application keeps the existing SQL Server LocalDB provider and connection string in `AdventurersGuild/appsettings.json`. From the repository root, apply the Identity and guild migrations with:

```powershell
dotnet ef database update --project AdventurersGuild\AdventurersGuild.csproj
```

The application startup does not silently replace the database. In development, the existing migrations endpoint remains available through the template pipeline.

## Local Guildmaster provisioning

Roles are created idempotently at application startup. A new registration is never granted the Guildmaster role.

For a local-only initial Guildmaster, store credentials in User Secrets rather than source control:

```powershell
dotnet user-secrets set "Guildmaster:Email" "guildmaster@example.test" --project AdventurersGuild\AdventurersGuild.csproj
dotnet user-secrets set "Guildmaster:Password" "Use-a-local-password-that-is-not-committed" --project AdventurersGuild\AdventurersGuild.csproj
```

Start the application once. The configured account is created with confirmed email status and assigned the `Guildmaster` role. Remove the password secret after provisioning if it is no longer needed. Do not put these values in `appsettings.json`, migrations, sample data, or source code. Production provisioning should use an approved secret-management process rather than this local setup.

If the two settings are absent, role creation still occurs but no user is created or promoted.

## Fictional sample data

After signing in as the local Guildmaster, use `/guild` to create fictional records such as:

- Adventurers: `Ari Quickstep` (Ranger, level 5), `Borin Stonehand` (Fighter, level 5), and `Celia Brightspark` (Wizard, level 7).
- Party: `Silver Lanterns`, containing the three adventurers.
- Quest: `The Missing Astrolabe`, minimum level 5, reward 250 gold.

These records are entered through the application and are not automatically inserted into a shared database.

## Verification

Build the application with:

```powershell
dotnet build AdventurersGuild\AdventurersGuild.csproj
```

The guild page is authenticated. Guild Members can view and filter data but all mutation service calls require the `Guildmaster` role, even if a request bypasses the UI.
