# Security Policy

## Supported Versions

Only the latest release receives fixes and security patches.
Previous and legacy versions are not supported; please update to the
[latest release](https://github.com/sn4k3/UVtools/releases/latest) before reporting.

| Version | Supported          |
| ------- | ------------------ |
| 7.x     | :white_check_mark: |
| < 7.0   | :x:                |

## Reporting a Vulnerability

**Please do not report security vulnerabilities through public GitHub issues, discussions, or pull requests.**

Report them privately through GitHub's
[private vulnerability reporting](https://github.com/sn4k3/UVtools/security/advisories/new)
(**Security** tab → **Report a vulnerability**).

Please include as much of the following as you can:

- The affected UVtools version, operating system, and component (UI, CLI, Core library, installer, …)
- The type of issue (e.g. code execution or memory corruption through a crafted print file, path traversal, unsafe update download)
- Step-by-step instructions to reproduce it, and a sample file or proof of concept if possible
- The impact, including how an attacker could exploit it

You should receive a response within a few days. Once the issue is confirmed, a fix will be released as soon as
possible and the advisory will be published, crediting the reporter unless you prefer to stay anonymous.

## Scope

UVtools opens files from many third-party printer and slicer formats, so issues triggered by malicious or malformed
files are in scope. User scripts run with full trust by design, so running a script you chose to load is not a
vulnerability. Bugs without a security impact (crashes on valid files, wrong output, etc.) should be reported as
regular [issues](https://github.com/sn4k3/UVtools/issues/new/choose).
