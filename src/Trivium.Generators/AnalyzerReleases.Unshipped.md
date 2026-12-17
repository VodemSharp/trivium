; Unshipped analyzer release
; https://github.com/dotnet/roslyn-analyzers/blob/main/src/Microsoft.CodeAnalysis.Analyzers/ReleaseTrackingAnalyzers.Help.md

### New Rules

 Rule ID       | Category | Severity | Notes
---------------|----------|----------|---------------------------------------------------
 TRIVIUM0001   | Trivium.Routing | Error | Duplicate route
 TRIVIUM0002   | Trivium.Routing | Error | Ambiguous routes
 TRIVIUM0003   | Trivium.Routing | Error | Multiple default routes
 TRIVIUM0004   | Trivium.Routing | Error | Unsupported handler return type
 TRIVIUM0005   | Trivium.Routing | Error | Unsupported handler parameter
 TRIVIUM0006   | Trivium.Routing | Error | Invalid callback data type
 TRIVIUM0007   | Trivium.Routing | Warning | Callback payload is longer than 64 bytes
 TRIVIUM0008   | Trivium.Routing | Error | Route targets UpdateKind.Unknown
 TRIVIUM0009   | Trivium.Routing | Error | Handler class mixes static and instance handlers
 TRIVIUM0010   | Trivium.Routing | Warning | Route has no description
 TRIVIUM0011   | Trivium.Routing | Error | Invalid bot name
 TRIVIUM0012   | Trivium.Routing | Error | More than one CancellationToken parameter
 TRIVIUM0013   | Trivium.Routing | Error | Handler is not accessible to generated code
 TRIVIUM0014   | Trivium.Routing | Error | Handler method is generic
 TRIVIUM0015   | Trivium.Routing | Error | Invalid route template
 TRIVIUM0016   | Trivium.Routing | Error | Invalid bot controller
 TRIVIUM0017   | Trivium.Routing | Warning | Command metadata on a route without a template
 TRIVIUM0018   | Trivium.Routing | Error | Invalid command localization
