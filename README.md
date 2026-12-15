# Juego Lenguajes

Proyecto Unity 2D – Lenguajes de Programación (UEES). Unity 6000.6.9f1.

## Integrantes y distribución de roles

| Integrante | Nivel | Personaje / Boss | Conceptos de grupo |
|---|---|---|---|
| Fernando Costa | Nivel 1 – Cueva (espada) | Fantasy Knight / Murciélago | GameManager con eventos (5) + HUD |
| (por confirmar) | Nivel 2 – Castillo (arco) | Archer Hero / Caballero azul | Interfaz común (3) + Colecciones y LINQ (7) |
| (por confirmar) | Nivel 3 – Cielo (magia) | Necromancer / Encapuchado rojo | Guardado JSON con excepciones (8) |
| Todos | Menú principal, escena final, créditos, integración y pruebas | | |

### Cambios en la distribución
- 2026-12-14: distribución inicial.

## Estructura de carpetas

- `Assets/Scripts/Comun` – GameManager, HUD, guardado, interfaz común (código compartido)
- `Assets/Scripts/<Nombre>` – scripts de la escena de cada integrante
- `Assets/Sprites`, `Assets/Prefabs`, `Assets/Animaciones` – misma división: `Comun` + una carpeta por integrante
- `Assets/Scenes` – MenuPrincipal, Nivel1, Nivel2, Nivel3, EscenaFinal

## Reglas de trabajo

- Cada uno edita solo su escena y sus carpetas.
- GameManager y HUD son prefabs en `Prefabs/Comun`: se usan, no se modifican sin avisar a su dueño.
- Tags, layers y Build Settings: avisar antes de cambiarlos.
- Siempre `pull` antes de empezar y antes de `push`. Una rama por integrante; merge a `main` cuando algo funcione.

## Créditos de assets

- Fantasy Knight – (autor, enlace)
- Archer Hero – Kronovi (itch.io)
- Necromancer (Free) – CreativeKind (creativekind.itch.io/necromancer-free)
- Dark Fantasy Enemies – (autor, enlace)
- Mossy Cavern – (autor, enlace)
