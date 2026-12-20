## Logging Guidelines

- Use structured logging with named properties.
- Never use string interpolation in log message templates.
- Use appropriate log levels:
  - Debug: diagnostic information.
  - Information: normal application operations.
  - Warning: recoverable problems.
  - Error: failed operations and exceptions.
- Include relevant context in log messages.
- Never log passwords, tokens or sensitive information.
- Avoid unnecessary logging in frequently executed code.
- Log exceptions where they can be meaningfully handled.
- Avoid logging the same exception multiple times.