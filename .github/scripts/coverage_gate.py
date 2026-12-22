"""NFR-41 lefedettségi kapu: az Iparker.Dwh.Core sorlefedettsége legalább a küszöb.

Bemenet: a ReportGenerator által összefésült Cobertura XML.
Ha a Core-ban még nincs mérhető sor (a csomag hiányzik a riportból), a kapu
figyelmeztetéssel átenged; az első Core-kódtól kezdve automatikusan érvényes (T-0.5).

Használat: python coverage_gate.py <cobertura.xml> [csomagnév] [küszöb]
"""

import sys
import xml.etree.ElementTree as ET


def main() -> int:
    if len(sys.argv) < 2:
        print("Használat: coverage_gate.py <cobertura.xml> [csomagnév] [küszöb]")
        return 2

    path = sys.argv[1]
    package_name = sys.argv[2] if len(sys.argv) > 2 else "Iparker.Dwh.Core"
    threshold = float(sys.argv[3]) if len(sys.argv) > 3 else 0.90

    root = ET.parse(path).getroot()
    package = next(
        (p for p in root.iter("package") if p.get("name") == package_name),
        None,
    )

    if package is None:
        print(
            f"::warning title=NFR-41::A(z) {package_name} nem szerepel a lefedettségi "
            "riportban (még nincs mérhető sor); a kapu átenged."
        )
        return 0

    line_rate = float(package.get("line-rate", "0"))
    message = f"{package_name} sorlefedettség: {line_rate:.1%} (küszöb: {threshold:.0%})"
    if line_rate + 1e-9 < threshold:
        print(f"::error title=NFR-41::{message}")
        return 1

    print(f"::notice title=NFR-41::{message}")
    return 0


if __name__ == "__main__":
    sys.exit(main())
