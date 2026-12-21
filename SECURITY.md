# Security policy

## Supported versions

Security fixes go to the latest release of each supported major version, listed in the Requirements table of the README.

## Reporting a vulnerability

Please do not open a public issue for a security problem. Use GitHub's private vulnerability reporting instead: open the repository's **Security** tab and choose **Report a vulnerability**.

Include what you found, the package version, the Umbraco version, and steps to reproduce it. We aim to acknowledge a report within a few working days.

This package decides where a hosted MCP sign-in is sent. It does not handle passwords or tokens itself, but a flaw that redirects a sign-in somewhere unintended is in scope.
