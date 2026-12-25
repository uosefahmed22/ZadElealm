# Admin dashboard conventions

Every page follows the same path:

```text
Controller -> MediatR command or query -> handler -> IUnitOfWork / DbContext / Identity -> dashboard model -> View
```

| Folder | Holds |
|---|---|
| `Controllers` | Binding, authorization, sending one request, choosing the view or redirect |
| `Commands/<Feature>Command` | Requests that change data |
| `Queries/<Feature>Query` | Requests that only read |
| `Handlers/<Feature>Handler` | One handler per request |
| `Services` | Work shared by several features, or an external system such as YouTube or Gemini |
| `Options` | Typed settings, one class per configuration section |
| `Dto`, `Models` | What views display and forms post. Views never receive entities |
| `Mappers` | Entity to dashboard model |
| `Extensions` | Service registration, one file per concern |
| `wwwroot/js/pages` | Page scripts. A script stays in its view only when it needs a value from Razor, as in the report pages |

## Reading and writing data

- **Writes** go through `IUnitOfWork`.
- **Simple reads** (one entity, a whole list, or an existing specification) go through `IUnitOfWork` with its no-tracking methods.
- **Screen reads** that need a projection, paging, totals or a join use `AppDbContext` directly inside the query handler, always no-tracking and always selecting into a dashboard model. The specification evaluator returns whole entities, so it would load more than the screen shows.
- **Users and roles** go through `UserManager` and `RoleManager`, except the users list, which is a screen read.

## Other rules

- Use the dashboard's own types, not the ones in `ZadElealm.Apis`. The project reference stays because it also decides which API endpoints this app hosts.
- Handlers and controllers read settings from `Options`, not from `IConfiguration` keys.
- Properties on posted models decide validation: a non-nullable `string` is required. Changing nullability changes the form.

`DashboardArchitectureTests` checks the rules that can be checked automatically.
