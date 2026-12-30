#!/usr/bin/env python3
"""Create a backend module with the four Clean Architecture projects (ADR-008).

Usage: python3 scripts/new_module.py <ModuleName>

Creates Domain, Application, Infrastructure and Contracts projects under
backend/src/Modules/<ModuleName>/ and regenerates backend/VitalCare.slnx.
After running it, reference the Infrastructure project from VitalCare.Api and, in Program.cs,
call Add<ModuleName>Module and add .AddApplicationPart(typeof(<ModuleName>Module).Assembly)
to AddControllers().

No controller is created: add Infrastructure/Controllers/ with the first real endpoint. A
controller only calls a handler and translates its result (full example in ADR-008):

    [ApiController]
    [Route("<resources>")]
    public sealed class <Resources>Controller(IQueryHandler<TQuery, TResult> handler) : ControllerBase
    {
        [HttpGet]
        [Authorize(Policy = "<policy>")]  // or [AllowAnonymous]; one of them on every action
        public async Task<ActionResult<TResponse>> Get(CancellationToken cancellationToken)
        {
            var result = await handler.HandleAsync(new TQuery(), cancellationToken);
            return result.IsSuccess ? Ok(TResponse.From(result.Value)) : result.Error.ToProblem();
        }
    }
"""

from __future__ import annotations

import re
import sys
from pathlib import Path

BACKEND = Path(__file__).resolve().parent.parent / "backend"
MODULES = BACKEND / "src" / "Modules"

SDK = '<Project Sdk="{sdk}">\n\n{body}</Project>\n'


def project_reference(path: str) -> str:
    return f'    <ProjectReference Include="{path}" />\n'


def item_group(lines: list[str]) -> str:
    return "  <ItemGroup>\n" + "".join(lines) + "  </ItemGroup>\n\n" if lines else ""


def csproj(module: str, layer: str) -> str:
    kernel = "..\\..\\..\\Shared\\VitalCare.Shared.Kernel\\VitalCare.Shared.Kernel.csproj"
    shared_infra = "..\\..\\..\\Shared\\VitalCare.Shared.Infrastructure\\VitalCare.Shared.Infrastructure.csproj"
    sibling = lambda name: f"..\\VitalCare.Modules.{module}.{name}\\VitalCare.Modules.{module}.{name}.csproj"
    body = ""
    if layer == "Domain":
        body = item_group([project_reference(kernel)])
    elif layer == "Application":
        body = item_group(
            [project_reference(kernel), project_reference(sibling("Domain")), project_reference(sibling("Contracts"))]
        )
    elif layer == "Infrastructure":
        body = item_group(
            [
                project_reference(shared_infra),
                project_reference(sibling("Application")),
                project_reference(sibling("Domain")),
                project_reference(sibling("Contracts")),
            ]
        )
        body = '  <ItemGroup>\n    <FrameworkReference Include="Microsoft.AspNetCore.App" />\n  </ItemGroup>\n\n' + body
    sdk = "Microsoft.NET.Sdk"
    return SDK.format(sdk=sdk, body=body)


MODULE_REGISTRATION = '''using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace VitalCare.Modules.{module}.Infrastructure;

public static class {module}Module
{{
    public static IServiceCollection Add{module}Module(
        this IServiceCollection services,
        IConfiguration configuration)
    {{
        return services;
    }}
}}
'''


def create_module(module: str) -> None:
    if not re.fullmatch(r"[A-Z][A-Za-z0-9]*", module):
        sys.exit("Module name must be PascalCase, for example 'Quoting'.")
    root = MODULES / module
    if root.exists():
        sys.exit(f"Module {module} already exists.")
    for layer in ("Domain", "Application", "Infrastructure", "Contracts"):
        name = f"VitalCare.Modules.{module}.{layer}"
        folder = root / name
        folder.mkdir(parents=True)
        (folder / f"{name}.csproj").write_text(csproj(module, layer), encoding="utf-8", newline="\n")
        if layer == "Infrastructure":
            (folder / f"{module}Module.cs").write_text(
                MODULE_REGISTRATION.format(module=module), encoding="utf-8", newline="\n"
            )
    print(f"Created module {module} in {root}")


def regenerate_solution() -> None:
    def projects(pattern: str) -> list[str]:
        return sorted(p.relative_to(BACKEND).as_posix() for p in BACKEND.glob(pattern))

    sections = [
        ("/src/", projects("src/VitalCare.Api/*.csproj")),
        ("/src/Shared/", projects("src/Shared/*/*.csproj")),
        ("/tests/", projects("tests/*/*.csproj")),
    ]
    for module in sorted(p.name for p in MODULES.glob("*") if p.is_dir()):
        sections.append((f"/src/Modules/{module}/", projects(f"src/Modules/{module}/*/*.csproj")))

    lines = ["<Solution>"]
    for folder, paths in sections:
        if not paths:
            continue
        lines.append(f'  <Folder Name="{folder}">')
        lines.extend(f'    <Project Path="{path}" />' for path in paths)
        lines.append("  </Folder>")
    lines.append("</Solution>")
    (BACKEND / "VitalCare.slnx").write_text("\n".join(lines) + "\n", encoding="utf-8", newline="\n")


if __name__ == "__main__":
    if len(sys.argv) == 2 and sys.argv[1] == "--regenerate-solution":
        regenerate_solution()
    elif len(sys.argv) == 2:
        create_module(sys.argv[1])
        regenerate_solution()
    else:
        sys.exit(__doc__)
