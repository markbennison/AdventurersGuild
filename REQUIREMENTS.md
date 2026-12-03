# Client brief: The Adventurers’ Guild

The Guildmaster of a fantasy adventurers’ guild needs a system to manage registered adventurers, questing parties and quests. Paper ledgers make it difficult to determine who belongs to a party, whether a party is qualified for a quest and which quests have already been completed. The guild needs a small, secure internal web application, not a game.

## Table 1. Domain entities

| Entity | Required information and relationships |
| --- | --- |
| Adventurer | Name, character class, level (1–20). May belong to multiple parties. |
| Party | Name and members. Many-to-many relationship with Adventurer. |
| Quest | Title, minimum level (1–20), gold reward, status and optional assigned party. A party can undertake multiple quests over time. |

## Table 2. Functional requirements

| ID | Requirement |
| --- | --- |
| FR01 | Authenticated users can view adventurers, parties and quests; anonymous users cannot access guild data. |
| FR02 | Guildmasters can create, view and edit adventurers and parties, and add or remove party members. |
| FR03 | Guildmasters can create and edit available quests; users can filter quests by status. |
| FR04 | Guildmasters can assign an available quest to an eligible party. Assignment changes status to In Progress. |
| FR05 | Guildmasters can complete an In Progress quest. Completion changes status to Completed and retains the assigned party. |
| FR06 | Guild Members have read-only access. All mutations require Guildmaster authorisation enforced on the server. |
| FR07 | Data persists after application restart. Invalid operations display clear messages without changing stored data. |

## Table 3. Business rules

| ID | Rule |
| --- | --- |
| BR01 | Names and quest titles must not be blank; adventurer and minimum quest levels must be integers from 1 to 20 inclusive; gold reward must be a positive integer. |
| BR02 | A party may contain at most four distinct adventurers. Empty parties may exist but cannot undertake quests. |
| BR03 | A quest can be assigned only to a party with two to four members, all meeting the minimum quest level. |
| BR04 | Only Available quests can be assigned; only In Progress quests can be completed. Completed quests cannot be reassigned or edited. |
| BR05 | Party membership and member levels cannot change while that party has an In Progress quest. Quest eligibility fields cannot change while In Progress. |

## Technical constraints

- Use relational persistence and meaningful entity relationships. For C# use EF Core, the template Identity provider and migrations; use concrete services with `IDbContextFactory` where appropriate. Preserve the existing template database provider.
- Use framework password hashing and role checks. New registrations receive read-only access, never Guildmaster. Provision the initial Guildmaster through a documented local setup mechanism using a password supplied at runtime or through user secrets; never hard-code credentials.
- Keep business rules outside UI-only validation. Handle missing records and rejected operations without corrupting data.
- Keep the application small: no combat simulation, payments, inventory, public deployment or external APIs. Deletion is optional and outside the core scope.
- Use isolated databases for automated persistence tests. Provide setup instructions and fictional sample data.