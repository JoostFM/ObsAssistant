---
name: dotnet-development
description: Guidance for implementing and maintaining .NET code in this repository.
---

# .NET Development

Do not throw `System.Exception` from user code. Throw a more specific exception that describes the failure.
Use dependency injection for all dependencies, including logging and configuration.