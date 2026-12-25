from pathlib import Path

from docx import Document


SOURCE = Path(
    r"C:\Users\lenovo\Documents\Codex\2026-09-08\i\outputs\Youssef_Ahmed_Backend_Developer_CV_Updated.docx"
)
OUTPUT = Path(r"D:\Projects\ZadElealm\output\Youssef_Ahmed_Backend_Developer_CV_Final.docx")


REPLACEMENTS = {
    "Junior .NET Backend Developer with freelance experience building and delivering web applications for clients using C#, ASP.NET Core, Entity Framework Core, and SQL Server. Hands-on experience in REST APIs, authentication, automated testing, and Angular integration. Seeking a junior backend role within a software development team.":
        "Junior .NET Backend Developer with freelance experience delivering secure, tested web applications for real clients. Builds REST APIs and MVC dashboards with C#, ASP.NET Core, EF Core, and SQL Server, with hands-on Angular experience delivering responsive frontend flows and end-to-end API integration.",
    "Security & Testing: ASP.NET Core Identity, JWT, Role-Based Access Control, xUnit, Integration Testing":
        "Security & Testing: ASP.NET Core Identity, JWT, RBAC, xUnit, Integration Testing, Vitest",
    "Frontend: Angular, TypeScript, JavaScript, HTML, CSS, API Integration":
        "Frontend: Angular 21, TypeScript, JavaScript, HTML5, CSS3, Responsive Web Design, API Integration",
    "Technologies: .NET 10, ASP.NET Core Web API/MVC, EF Core, SQL Server, Angular":
        "Technologies: .NET 10, ASP.NET Core Web API/MVC, EF Core, SQL Server, Angular 21, xUnit",
    "\u2022 Implemented reservation lifecycle rules, filtering, discounts, and background services; added automated tests and configured Docker and GitHub Actions CI.":
        "\u2022 Implemented reservation lifecycle rules, filtering, discounts, and background services; configured Docker and GitHub Actions CI; wrote 19 unit tests and one SQL Server integration test, all passing.",
    "Technologies: ASP.NET Core Web API/MVC, EF Core, SQL Server, Angular, xUnit":
        "Technologies: .NET 8, ASP.NET Core Web API/MVC, EF Core, SQL Server, Angular 21, xUnit, Vitest",
    "\u2022 Built an educational platform with an Angular client and MVC admin dashboard, using Onion Architecture and CQRS/MediatR.":
        "\u2022 Built the complete platform: ASP.NET Core API, Angular 21 student application, and MVC admin dashboard, using Onion Architecture and CQRS/MediatR for an initial pilot of 100+ users.",
    "\u2022 Implemented course progress, quizzes, assessments, reviews, and PDF certificates, with JWT authentication and automated backend and frontend tests.":
        "\u2022 Delivered responsive RTL flows for authentication, course discovery and learning, quizzes, assessments, favorites, leaderboards, reviews, and certificates; validated critical behavior with 173 passing .NET tests and 140 passing Angular tests.",
}


def main() -> None:
    doc = Document(SOURCE)
    found = set()

    for paragraph in doc.paragraphs:
        original = paragraph.text
        if original not in REPLACEMENTS:
            continue

        replacement = REPLACEMENTS[original]
        if not paragraph.runs:
            paragraph.add_run(replacement)
        else:
            paragraph.runs[0].text = replacement
            for run in paragraph.runs[1:]:
                run.text = ""
        found.add(original)

    missing = set(REPLACEMENTS) - found
    if missing:
        raise RuntimeError(f"Expected paragraphs were not found: {sorted(missing)}")

    OUTPUT.parent.mkdir(parents=True, exist_ok=True)
    doc.save(OUTPUT)

    check = Document(OUTPUT)
    text = "\n".join(p.text for p in check.paragraphs)
    assert "173 passing .NET tests and 140 passing Angular tests" in text
    assert "19 unit tests and one SQL Server integration test" in text
    assert "Angular 21 student application" in text
    assert "yousefahmed0022@gmail.com" not in text
    assert "uosefahmed0022@gmail.com" in text

    hyperlink_targets = {
        rel.target_ref
        for rel in check.part.rels.values()
        if "hyperlink" in rel.reltype
    }
    assert len(hyperlink_targets) == 9, hyperlink_targets
    print(f"Updated CV saved to {OUTPUT}")


if __name__ == "__main__":
    main()
