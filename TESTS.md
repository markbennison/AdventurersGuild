# Adventurers' Guild – Automated Test Specification

## Purpose

This document defines the automated test scenarios and expected outcomes
for the Adventurers' Guild application.

Expected outcomes are derived from REQUIREMENTS.md and are independent
of the current implementation.

## BR01 – Domain Validation

| Test ID | Requirement | Scenario | Expected Outcome |
| --- | --- | --- | --- |
| T01 | BR01 | Create an adventurer with level 0 | Rejected |
| T02 | BR01 | Create an adventurer with level 1 | Accepted |
| T03 | BR01 | Create an adventurer with level 20 | Accepted |
| T04 | BR01 | Create an adventurer with level 21 | Rejected |
| T05 | BR01 | Create an adventurer with a blank name | Rejected |
| T06 | BR01 | Create a party with a blank name | Rejected |
| T07 | BR01 | Create a quest with a blank title | Rejected |
| T08 | BR01 | Create a quest with minimum level 0 | Rejected |
| T09 | BR01 | Create a quest with minimum level 1 | Accepted |
| T10 | BR01 | Create a quest with minimum level 20 | Accepted |
| T11 | BR01 | Create a quest with minimum level 21 | Rejected |
| T12 | BR01 | Create a quest with a gold reward of 0 | Rejected |
| T13 | BR01 | Create a quest with a gold reward of 1 | Accepted |

## BR02 – Party Membership

| Test ID | Requirement | Scenario | Expected Outcome |
| --- | --- | --- | --- |
| T14 | BR02 | Create an empty party | Accepted |
| T15 | BR02 | Add a fourth distinct adventurer to a party | Accepted; party contains four members |
| T16 | BR02 | Add a fifth adventurer to a party | Rejected; party retains four members |
| T17 | BR02 | Add an existing member to the same party again | Rejected; membership remains unchanged |
| T18 | BR02 | Add an adventurer to a second party | Accepted; adventurer belongs to both parties |

## BR03 – Quest Eligibility

| Test ID | Requirement | Scenario | Expected Outcome |
| --- | --- | --- | --- |
| T19 | BR03 | Assign a quest to an empty party | Rejected |
| T20 | BR03 | Assign a quest to a party containing one eligible member | Rejected |
| T21 | BR03 | Assign a quest to a party containing two eligible members | Accepted |
| T22 | BR03 | Assign a quest to a party containing four eligible members | Accepted |
| T23 | BR03 | Assign a quest to a party where one member is below the minimum level | Rejected |
| T24 | BR03 | Assign a quest where all party members exactly meet the minimum level | Accepted |
| T25 | BR03 | Assign a quest where all party members exceed the minimum level | Accepted |

## BR04 – Quest Status and Lifecycle

| Test ID | Requirement | Scenario | Expected Outcome |
| --- | --- | --- | --- |
| T26 | BR04 | Assign an Available quest to an eligible party | Accepted; status becomes In Progress and assigned party is retained |
| T27 | BR04 | Reassign an In Progress quest to another eligible party | Rejected; original assignment remains unchanged |
| T28 | BR04 | Complete an Available quest | Rejected; status remains Available |
| T29 | BR04 | Complete an In Progress quest | Accepted; status becomes Completed and assigned party is retained |
| T30 | BR04 | Reassign a Completed quest | Rejected |
| T31 | BR04 | Edit a Completed quest | Rejected |
| T32 | BR04 | Complete an already Completed quest | Rejected |

## BR05 – Restrictions During Active Quests

| Test ID | Requirement | Scenario | Expected Outcome |
| --- | --- | --- | --- |
| T33 | BR05 | Add a member to a party undertaking an In Progress quest | Rejected; membership remains unchanged |
| T34 | BR05 | Remove a member from a party undertaking an In Progress quest | Rejected; membership remains unchanged |
| T35 | BR05 | Change the level of an adventurer undertaking an In Progress quest | Rejected; original level is retained |
| T36 | BR05 | Change the minimum level of an In Progress quest | Rejected; original minimum level is retained |
| T37 | BR05 | Add a member to a party after its only In Progress quest has been completed | Accepted, subject to other business rules |
| T38 | BR05 | Change an adventurer's level after all their active quests have been completed | Accepted, subject to other business rules |
| T39 | BR05 | Change the level of an adventurer belonging to multiple parties when one party has an In Progress quest | Rejected; original level is retained |

## FR01 and FR06 – Authentication and Authorisation

| Test ID | Requirement | Scenario | Expected Outcome |
| --- | --- | --- | --- |
| T40 | FR01 | Authenticated Guild Member attempts to retrieve guild data | Accepted |
| T41 | FR01 | Unauthenticated user attempts to access guild data | Access denied |
| T42 | FR06 | Guildmaster creates a valid adventurer | Accepted |
| T43 | FR06 | Guild Member attempts to create an adventurer | Rejected |
| T44 | FR06 | Guild Member attempts to modify an adventurer | Rejected |
| T45 | FR06 | Guild Member attempts to create a party | Rejected |
| T46 | FR06 | Guild Member attempts to modify party membership | Rejected |
| T47 | FR06 | Guild Member attempts to create or edit a quest | Rejected |
| T48 | FR06 | Guild Member attempts to assign a quest | Rejected |
| T49 | FR06 | Guild Member attempts to complete a quest | Rejected |
| T50 | FR06 | Unauthenticated user attempts a mutation | Rejected |
| T51 | FR06 | Register a new user through the normal registration process | Account does not receive Guildmaster privileges |

## FR07 – Persistence and Robustness

| Test ID | Requirement | Scenario | Expected Outcome |
| --- | --- | --- | --- |
| T52 | FR07 | Create a valid adventurer and retrieve it using a new database context | Adventurer is persisted and retrieved correctly |
| T53 | FR07 | Create a party and retrieve it using a new database context | Party is persisted and retrieved correctly |
| T54 | FR07 | Add an adventurer to a party and retrieve membership using a new database context | Membership is persisted correctly |
| T55 | FR07 | Successfully assign a quest and retrieve it using a new database context | Quest status and assigned party are persisted correctly |
| T56 | FR07 | Attempt to assign a quest to an ineligible party | Operation rejected; stored quest status and assigned party remain unchanged |
| T57 | FR07 | Attempt to update an adventurer that does not exist | Operation rejected with an appropriate error |
| T58 | FR07 | Attempt to assign a quest to a party that does not exist | Operation rejected with an appropriate error |
| T59 | FR07 | Attempt to complete a quest that does not exist | Operation rejected with an appropriate error |
| T60 | FR07 | Attempt to add a non-existent adventurer to a party | Operation rejected; membership remains unchanged |

## FR02 and FR03 – Application Functionality

| Test ID | Requirement | Scenario | Expected Outcome |
| --- | --- | --- | --- |
| T61 | FR02 | Update a valid adventurer | Updated details are persisted |
| T62 | FR02 | Update a valid party name | Updated name is persisted |
| T63 | FR02 | Remove an existing member from a party without an active quest | Membership is removed |
| T64 | FR03 | Update an Available quest with valid information | Updated details are persisted |
| T65 | FR03 | Filter quests by Available status | Only Available quests are returned |
| T66 | FR03 | Filter quests by In Progress status | Only In Progress quests are returned |
| T67 | FR03 | Filter quests by Completed status | Only Completed quests are returned |
| T68 | FR03 | Retrieve quests without a status filter | All quests are returned |

## Testing Constraints

- Use the Arrange, Act, Assert pattern.
- Use actual production methods rather than duplicated test-only logic.
- Use parameterised tests where appropriate.
- Ensure tests are independent and repeatable.
- Use isolated and disposable databases for relational integration tests.
- Never execute automated tests against the development database.
- Verify persisted state following successful and rejected operations.
- Verify server-side authorisation rather than relying on hidden UI controls.
- Do not change expected outcomes to accommodate incorrect implementation.
- Do not weaken authentication or authorisation to make tests pass.
- Report tests that cannot be implemented or executed, explaining why.
- Document limitations arising from differences between database providers.

## Test Results

Record actual test execution results after implementation.

| Metric | Result |
| --- | --- |
| Specified scenarios | 68 |
| Automated tests implemented | Not yet recorded |
| Tests passed | Not yet executed |
| Tests failed | Not yet executed |
| Tests skipped | Not yet executed |
| Outstanding coverage gaps | Not yet reviewed |