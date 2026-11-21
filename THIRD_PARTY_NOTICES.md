# THIRD PARTY NOTICES

This project (CAD-MCP) includes and depends on the following third-party software:

## 1. .NET Runtime / SDK

- **Component**: Microsoft .NET Runtime and SDK (net8.0, net10.0)
- **Publisher**: Microsoft Corporation
- **License**: MIT License (https://github.com/dotnet/runtime/blob/main/LICENSE.TXT)
- **Usage**: Runtime and build toolchain for all managed components.

## 2. Autodesk AutoCAD .NET API (acdbmgd.dll / acmgd.dll / accoremgd.dll)

- **Component**: AutoCAD .NET Application Programming Interface
- **Publisher**: Autodesk, Inc.
- **License**: Proprietary — distributed under the Autodesk Developer Network terms.
  This project does NOT redistribute any Autodesk binaries. Users must have a
  licensed copy of AutoCAD installed; the plug-in references the SDK assemblies
  at runtime only.
- **Usage**: CAD object database access, transaction management, UI integration.

## 3. Model Context Protocol (MCP) Specification

- **Component**: MCP protocol definitions (schema, transport conventions)
- **Publisher**: Anthropic PBC and contributors (open standard)
- **License**: MIT (specification and reference implementations)
- **Usage**: Wire protocol compatibility for stdio and Streamable HTTP transports.

## 4. xUnit Testing Framework (dev-dependency)

- **Component**: xunit, xunit.runner.visualstudio
- **License**: Apache-2.0
- **Usage**: Automated test execution. Build/test-time only; not distributed in
  the runtime bundle.

## Notes

- No third-party code is copied or embedded. All integrations are via public
  APIs, protocols, or standard package references.
- Autodesk components are load-time dependencies only; end users must possess
  valid AutoCAD licenses per Autodesk EULA.
- This file is generated for Apache-2.0 §4(d) compliance. Corrections and
  additions are welcome via pull request.
