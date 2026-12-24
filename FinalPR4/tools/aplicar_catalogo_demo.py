#!/usr/bin/env python3
"""Copy the prepared catalog UI and add an idempotent sample catalog in a Ventas app."""
from __future__ import annotations

import shutil
import sqlite3
import sys
from pathlib import Path

SOURCE = Path(__file__).resolve().parents[1]
TARGET = Path(sys.argv[1] if len(sys.argv) > 1 else "/root/app/Ventas").resolve()

FILES = [
    ("Views/Shared/_Layout.cshtml", "Views/Shared/_Layout.cshtml"),
    ("Views/Catalogo/Index.cshtml", "Views/Catalogo/Index.cshtml"),
    ("Views/Ventas/Nueva.cshtml", "Views/Ventas/Nueva.cshtml"),
    ("wwwroot/sitio.css", "wwwroot/sitio.css"),
]
for source_rel, target_rel in FILES:
    destination = TARGET / target_rel
    destination.parent.mkdir(parents=True, exist_ok=True)
    shutil.copy2(SOURCE / source_rel, destination)

source_images = SOURCE / "wwwroot/images/productos"
target_images = TARGET / "wwwroot/images/productos"
target_images.mkdir(parents=True, exist_ok=True)
for image in source_images.glob("*.svg"):
    shutil.copy2(image, target_images / image.name)

categories = ["Papelería", "Papel y cartulina", "Arte", "Organización", "Adhesivos y corte"]
products = [
    ("Papelería", "Lápiz HB", 250, 60),
    ("Papelería", "Borrador blanco", 180, 45),
    ("Papelería", "Marcador fluorescente", 650, 35),
    ("Papelería", "Regla 30 cm", 400, 30),
    ("Papelería", "Sacapuntas metálico", 500, 25),
    ("Papel y cartulina", "Papel bond A4 x100", 1200, 40),
    ("Papel y cartulina", "Cartulina de color", 450, 55),
    ("Papel y cartulina", "Papel crepé surtido", 700, 32),
    ("Papel y cartulina", "Papel seda surtido", 550, 30),
    ("Papel y cartulina", "Block de dibujo A4", 2200, 24),
    ("Arte", "Lápices de color x12", 2800, 26),
    ("Arte", "Pinceles x6", 3500, 18),
    ("Arte", "Témperas x6", 3200, 22),
    ("Arte", "Paleta mezcladora", 1200, 20),
    ("Arte", "Foami surtido", 500, 40),
    ("Organización", "Cuaderno espiral A4", 2400, 35),
    ("Organización", "Archivador oficio", 3600, 18),
    ("Organización", "Separadores A4 x5", 1500, 25),
    ("Organización", "Notas adhesivas", 900, 30),
    ("Organización", "Estuche escolar", 4200, 15),
    ("Adhesivos y corte", "Tijera escolar", 1400, 24),
    ("Adhesivos y corte", "Pegamento en barra", 650, 36),
    ("Adhesivos y corte", "Silicona en barra x10", 2800, 28),
    ("Adhesivos y corte", "Cúter mediano", 1800, 16),
    ("Adhesivos y corte", "Cinta masking", 1300, 22),
]

database = TARGET / "App_Data/ventas.db"
if not database.is_file():
    raise SystemExit(f"No encontré la base existente: {database}")

with sqlite3.connect(database) as db:
    db.execute("PRAGMA foreign_keys=ON")
    db.execute("BEGIN IMMEDIATE")
    category_ids: dict[str, int] = {}
    for name in categories:
        row = db.execute("SELECT Id FROM Categorias WHERE Nombre=?", (name,)).fetchone()
        if row is None:
            db.execute("INSERT INTO Categorias(Nombre) VALUES(?)", (name,))
            row = db.execute("SELECT Id FROM Categorias WHERE Nombre=?", (name,)).fetchone()
        category_ids[name] = row[0]

    existing_samples = ["Bolígrafo", "Cartulina blanca", "Acuarelas x12", "Carpeta A4", "Cinta adhesiva"]
    placeholders = ",".join("?" for _ in existing_samples)
    already_inactive = db.execute(
        f"SELECT COUNT(*) FROM Productos WHERE Nombre IN ({placeholders}) AND Activo=0", existing_samples
    ).fetchone()[0]
    db.executemany("UPDATE Productos SET Activo=1 WHERE Nombre=?", ((name,) for name in existing_samples))
    inserted = 0
    activated = already_inactive
    for category, name, price, stock in products:
        category_id = category_ids[category]
        row = db.execute(
            "SELECT Id, Activo FROM Productos WHERE Nombre=? AND CategoriaId=? ORDER BY Id LIMIT 1",
            (name, category_id),
        ).fetchone()
        if row is None:
            db.execute(
                "INSERT INTO Productos(Nombre, CategoriaId, PrecioCentavos, Stock, Activo) VALUES(?,?,?,?,1)",
                (name, category_id, price, stock),
            )
            inserted += 1
        elif not row[1]:
            db.execute("UPDATE Productos SET Activo=1 WHERE Id=?", (row[0],))
            activated += 1
    db.commit()

print(f"UI e ilustraciones aplicadas en {TARGET}")
print(f"Productos de muestra añadidos: {inserted}; existentes reactivados: {activated}")
print("La base se actualizó sin borrar filas ni sobrescribir precios o stock existentes.")
