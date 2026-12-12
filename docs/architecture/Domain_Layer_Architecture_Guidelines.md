# Domain Layer Architecture Guidelines

Use the [approved decisions](Architecture_Decisions.md) and [DDD domain model](DDD_DomainModel.md) before editing Domain. Inspect the existing aggregate, its value objects and entities, domain methods, and invariants. Reuse existing behavior and preserve aggregate boundaries unless a change is explicitly approved.

## Folders and ownership

| Folder | Purpose |
| --- | --- |
| `Aggregates/` | Aggregate roots, including `UserAccounts/Aggregates/UserAccount.cs`. Roots guard invariants and provide the entry points for state changes. |
| `Entities/` | Domain entities with identity and lifecycle within the approved boundary. The owning root controls changes to owned entities. |
| `ValueObjects/` | Values that validate their own construction. Prefer immutability and replace aggregate-owned values through root behaviors. |
| `Enums/` | Finite domain states and classifications. |
| `Exceptions/` | Exceptions specific to an aggregate or domain area. |
| `Rules/` | Domain rules and policies that warrant a named, reusable abstraction. |
| `Events/` | Meaningful business events when required by an approved change. |
| `Services/` | Domain operations that do not naturally belong to a single object. |
| `Common/` | Global domain exceptions only, such as the existing `DomainException`. |

Organize folders by domain capability. Avoid empty scaffolding and generic `Entity.cs`, `AggregateRoot.cs`, or `ValueObject.cs` bases. A folder-only task stays within its requested scope. A request for the entire Domain model should cover all approved roots and the supporting types required by them.

## Encapsulation

- Use controlled constructors or factories and private setters or get-only properties. Generate identities in the owning type where the current model does so.
- Expose read-only collections. Route changes through intention-revealing aggregate methods.
- Reference separate aggregates by identifier. Application Services coordinate cross-aggregate use cases and call domain behavior. Domain policies can govern business rules across concepts.
- Keep EF Core, repositories, HTTP, UI DTOs, Python, and ML dependencies outside Domain. Repository contracts live in Application. Infrastructure owns EF mapping and reconstitution.
- Preserve approved rules and avoid duplicate domain validation in orchestration layers. For example, construct a validated `PatientDemographics` value and apply it through `Patient.UpdateDemographics`.

For a proposed change, identify the owner, invariants, affected boundaries, and persistence impact. If the requirements leave the behavior open, document the question before changing the model.
