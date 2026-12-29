# Cross-module communication happens via Contracts + MediatR

Status: accepted

Modules never reference each other's implementation projects. Shared types live in Contracts projects; cross-module messages (commands, queries, notifications) are defined in the Contracts and handled via MediatR.

Considered Options:
- Project references between modules — rejected: it breaks the modular monolith boundary.
