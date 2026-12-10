# Innovation Hub

Proyecto del curso SOFT-12 Programación web avanzada, Universidad CENFOTEC.

## Identificación del equipo

- David Navarro
- Jorge García Núñez
- Gustavo Morera

**Sección:** SCV2
**Periodo:** III cuatrimestre 2026
**Docente facilitador:** Álvaro Cordero Peña

## Descripción del sistema

Innovation Hub es una aplicación web donde la comunidad universitaria publica ideas, necesidades y retos, declara las competencias que cada iniciativa requiere y forma equipos interdisciplinarios.

## Entrega 3 · ASP.NET Core y SQL Server

Se migraron registro, inicio y cierre de sesión, **iniciativas** (categoría A) y **solicitudes de participación** (categoría B). El servidor aplica autorización completa por propiedad y visibilidad. También incluye la consulta de catálogos, usuarios y equipos que usan estas pantallas, y el retiro de integrantes con registro del historial. La edición de perfiles y los proyectos siguen disponibles en el servidor Express del Avance 2.

El código de `cliente/` y el contrato HTTP/JSON son los de `entrega-2`. La consigna llama token a la credencial de sesión. Esta implementación la entrega en la cookie firmada `innovation.sid`, con ocho horas de duración, como espera React al usar `credentials: 'include'`. SQL Server guarda la huella de la sesión para comprobarla en cada solicitud y revocarla al cerrar sesión. React sigue consultando GitHub directamente cuando se usa el flujo de proyectos del Avance 2.

### Preparar SQL Server y User Secrets

Use el SDK de .NET 10, Node.js 24 LTS y una instancia de SQL Server 2022 o compatible. El siguiente ejemplo usa `sqlcmd` con autenticación integrada. Sustituya `localhost` por su instancia y use las opciones de autenticación **de su entorno**. En macOS puede conectarse a una instancia de SQL Server en otro equipo. Ejecutar desde la raíz del repositorio sobre una base nueva.

```powershell
sqlcmd -S localhost -E -b -Q "CREATE DATABASE InnovationHub COLLATE Latin1_General_100_BIN2"
sqlcmd -S localhost -E -b -d InnovationHub -i servidor-net/sql/01-esquema-y-catalogos.sql
```

También se puede ejecutar el script en un editor conectado a SQL Server que reconozca `GO`. El script crea tablas, claves e índices y carga los mismos catálogos que usa Express. La intercalación binaria preserva la comparación exacta de los IDs de catálogos. La búsqueda textual convierte a mayúsculas dentro de la base.

En el proyecto, guarde la cadena de conexión y una clave de sesión aleatoria de al menos 32 bytes. Reemplace los valores entre comillas. En macOS o Linux se puede generar la clave con `openssl rand -hex 32`. Para el ejemplo de conexión integrada, ajuste el servidor y el certificado según su instalación.

```powershell
cd servidor-net
dotnet user-secrets set "ConnectionStrings:InnovationHub" "Server=localhost;Database=InnovationHub;Integrated Security=True;Encrypt=True"
dotnet user-secrets set "Sesion:Clave" "REEMPLAZAR_POR_UNA_CLAVE_ALEATORIA"
```

### Ejecutar y cargar datos de demostración

En PowerShell, desde `servidor-net/`:

```powershell
$env:ASPNETCORE_ENVIRONMENT = "Development"
$env:CLIENT_ORIGIN = "http://localhost:5173"
dotnet run --urls http://localhost:5080
```

En Bash o zsh se pueden pasar las variables delante del comando: `ASPNETCORE_ENVIRONMENT=Development CLIENT_ORIGIN=http://localhost:5173 dotnet run --urls http://localhost:5080`.

Para cargar una iniciativa pública y una solicitud pendiente, configure una contraseña local y ejecute `--seed-demo` en `Development` antes de iniciar la API. Las cuentas son `alicia.demo@example.test` (propietaria) y `marco.demo@example.test` (solicitante). Ambas usan el valor que configure aquí. Volver a ejecutar la carga conserva las cuentas existentes y la contraseña que ya tienen.

```powershell
dotnet user-secrets set "Demo:Contrasena" "REEMPLAZAR_POR_UNA_CONTRASEÑA_LOCAL"
dotnet run -- --seed-demo
```

En otra terminal, cree `cliente/.env.local` con `VITE_API_URL=http://localhost:5080/api`. En la raíz:

```powershell
cd cliente
npm ci
npm run dev -- --port 5173 --strictPort
```

Abra `http://localhost:5173`. Use `localhost` también en la dirección de la API para que el navegador envíe la cookie. Para repetir la demostración con el cliente exactamente como se etiquetó en Avance 2, puede abrir esa versión aparte con `git worktree add --detach ../innovation-hub-entrega-2 entrega-2` y usar la misma variable de entorno allí.

### Pruebas y presentación

La compilación .NET terminó sin errores ni advertencias. En SQL Server 2022 Developer se creó una base nueva con el script versionado y se ejecutó dos veces la carga de datos de demostración. Pasaron las 22 pruebas de React, 54 comprobaciones HTTP y el recorrido de Chromium con dos cuentas. La demostración comprobó registro, inicio de sesión, edición de iniciativa y solicitud, aceptación con alta en el equipo, archivo con historial y cierre de sesión. [Ejecución reproducible en GitHub Actions](https://github.com/DavidN0406/Innovation-hub/actions/runs/48152885176).

Desde la raíz ejecute `node pruebas/entrega-3.mjs` con la API activa en una base de pruebas. El script crea tres cuentas con correos únicos y comprueba sesión, filtros, formatos, permisos, creación, edición, decisiones y archivo. Si usa otro puerto, configure `API_URL` con el prefijo `/api`. Para presentar el flujo completo, registre dos cuentas, cree una iniciativa, edítela, solicite participar con la segunda cuenta, modifique la solicitud y acéptela con la propietaria. Verifique la incorporación en Equipo y elimine la iniciativa desde el detalle para demostrar el archivo con historial.

- [Respuestas con extractos del proyecto](docs/respuestas.md)
- [Modelo de datos y decisiones de implementación](docs/modelo-datos.md)
- [Contrato del Avance 2](docs/api-contract.md)
- [Servidor Express conservado para ejecutar el Avance 2](servidor-js/README.md)

## Estado del Avance 2

El cliente React se conecta a la API Express y MongoDB. Incluye registro, sesión recuperable al recargar, cierre de sesión real, perfiles, búsqueda de usuarios, iniciativas, solicitudes, equipos, conversión, proyectos y consulta pública de GitHub. Las operaciones de la aplicación principal usan la sesión del servidor.

La [guía de integración y prueba](docs/integracion-cliente.md) contiene los pasos de arranque, variables, semillas, recorrido con dos cuentas y comprobaciones previas a la entrega. El recorrido completo en navegador debe verificarse en el equipo con MongoDB disponible; una compilación correcta no lo sustituye.

### Ejecución

Use Node compatible (cliente: mínimo 22.22.0; preparación comprobada con 24.22.1). Prepare MongoDB como replica set siguiendo [servidor-js/README.md](servidor-js/README.md), configure su `.env` y cargue catálogos sobre una base nueva de demostración. Mantenga dos terminales abiertas:

```powershell
# Terminal 1, desde la raíz:
cd servidor-js
npm ci
npm run dev
```

```powershell
# Terminal 2, desde la raíz:
cd cliente
npm ci
npm run dev -- --port 5173 --strictPort
```

En `cliente/.env.local`:

```dotenv
VITE_API_URL=http://localhost:3000/api
VITE_PARTICIPACION_MOCK=false
VITE_GITHUB_API_URL=https://api.github.com
```

El servidor debe permitir `CLIENT_ORIGIN=http://localhost:5173`. Abra `http://localhost:5173`, con `localhost` también en la URL de la API. Reinicie Vite al cambiar variables. Las variables VITE son públicas y nunca deben contener secretos.

### Comprobaciones

Desde `cliente/`: `npm test`, `npm run lint`, `npm run build` y `npm run build:gustavo`. Esta integración pasó 22 pruebas del cliente y ambas compilaciones. Las pruebas nuevas comprueban peticiones y respuestas controladas; no sustituyen la verificación del servidor. Se mantienen los avisos existentes de Sass/Bootstrap.

Desde `servidor-js/`: `npm run lint` y `npm test`. Su suite usa MongoDB temporal. En el entorno de preparación de D7 no pudo arrancar ese proceso por un permiso del entorno; los resultados anteriores de Jorge constan en su informe histórico. Antes de etiquetar `entrega-2`, repetir el recorrido de la guía con servidor y base de datos reales.

### Documentación y demostración aislada

- [Contrato HTTP/JSON](docs/api-contract.md) y [modelo de datos](docs/modelo-datos.md).
- [Arranque de MongoDB, API y semillas](servidor-js/README.md).
- [Guía actual de integración y recorrido](docs/integracion-cliente.md).
- [Guía del servidor](docs/guia-servidor-j.md) e [informe histórico de Jorge](docs/revision-servidor-j.md).
- Colecciones de Postman: [participación](pruebas/participacion.postman_collection.json) y [servidor](pruebas/servidor.postman_collection.json).
- [Guía histórica de Gustavo](docs/integracion-gustavo.md) y [revisión anterior a D7](docs/revision-avance2.md).

Las referencias a «D7 pendiente» en documentos anteriores describen el estado previo a esta integración. La guía actual reemplaza esas instrucciones de conexión del cliente.

La entrada separada `npm run dev:gustavo` conserva la demostración de desarrollo con `VITE_PARTICIPACION_MOCK=true`. El selector de identidades solo es simulado. Esa variable no activa simulación en la aplicación principal, y producción siempre consulta la API real. Las compilaciones y dependencias permanecen fuera de Git.

## Prototipo del Avance 1

El Avance 1 es un prototipo navegable sin servidor ni base de datos. Los datos viven en archivos JSON del repositorio y en arreglos de JavaScript, y los cambios locales se conservan con localStorage. Este mecanismo pertenece al prototipo y no se usa como persistencia del Avance 2.

Pantallas incluidas: página principal, catálogo de iniciativas (con búsqueda y filtros), detalle de iniciativa (con la regla RN-03 de visibilidad), registro de iniciativa, modificación y eliminación, perfil de usuario y solicitud de participación.

## Estructura del proyecto

```
innovation-hub/
├── README.md
├── .gitignore
├── package.json
├── herramientas/
└── avance1/
    ├── index.html
    ├── paginas/    (catálogo, detalle, registro, perfil y solicitud)
    ├── datos/      (archivos JSON)
    ├── js/         (módulos de JavaScript)
    ├── scss/       (variables y parciales de Sass)
    ├── css/        (resultado compilado)
    └── img/
```

## Cómo compilar los estilos de Sass

Requiere Node.js. Desde la raíz del repositorio:

```
npm install
npx sass --quiet --load-path=node_modules avance1/scss/main.scss avance1/css/main.css
```

## Cómo ejecutar el prototipo

Abrir `avance1/index.html` en el navegador. No requiere instalación. El archivo `avance1/css/main.css` ya viene compilado en el repositorio.

Nota: como los datos se cargan con `fetch` desde archivos JSON, algunos navegadores bloquean esa lectura al abrir el archivo directamente. Si el catálogo aparece vacío, abrir el proyecto con la extensión Live Server de VS Code.

## Decisiones de diseño

- Se usa Bootstrap personalizado con Sass. Las variables propias (colores, tipografía, bordes y espaciados) sobrescriben las de origen de Bootstrap en `_variables.scss`.
- Los estilos se organizan en parciales por pantalla (`_navbar`, `_home`, `_tarjetas`, `_detalle`, `_formularios`, `_perfil`) para que cada integrante trabaje en archivos distintos.
- La barra de navegación se genera desde un solo arreglo en `nav.js`, así se mantiene igual en todas las pantallas.
- Todo el contenido variable se genera desde los datos con JavaScript, no está escrito en el HTML.
- La carga de datos usa `fetch` con `async` y `await` en `datos.js` y devuelve tres estados: listo, vacío y error.
- La búsqueda y los filtros por tipo, categoría y competencia se combinan sobre los datos ya cargados, y muestran un mensaje cuando no hay resultados.
- El detalle de iniciativa representa la regla RN-03: una iniciativa restringida solo muestra su resumen y un aviso de que el contenido completo no está disponible.
- Las acciones destructivas piden confirmación mediante un cuadro de diálogo.
- El código de JavaScript está dividido en módulos con responsabilidades separadas.
- Se diseñó pensando en el Avance 2, donde estas mismas pantallas se reescriben como componentes de React.

## Diseño de la base de datos (Tarea 3)
- [Modelo de datos en SQL Server](docs/modelo-datos.md)
- [Consultas SQL](docs/consultas.sql)
- [Diseño de rutas de lectura](docs/rutas.md)
- [Investigación de EF Core](docs/investigacion-efcore.md)


## Trabajo en equipo y commits

El trabajo se repartió por archivos para evitar conflictos: cada integrante fue dueño de sus páginas, módulos de JavaScript y parciales de Sass.

La tabla siguiente conserva el resumen histórico del repositorio. Para consultar el historial completo, incluidos los nueve commits de Gustavo, ejecutar `git log --oneline --decorate`.

## Resumen de commits

<!-- INICIO TABLA COMMITS -->

| # | Fecha | Hash | Mensaje |
|---|-------|------|---------|
| 1 | 2026-09-07 | 5072c81 | Crear estructura del avance 1 y documentacion inicial |
| 2 | 2026-09-07 | ab6acf1 | Coreccion en la documentacion inicial (.README) |
| 3 | 2026-09-07 | f5a1acb | Agregar tabla de resumen de commits |
| 4 | 2026-09-07 | 65eec6e | Prueba tabbla de commits automatica |
| 5 | 2026-09-07 | 2bf36d1 | Segunda prueba tabla automatica |
| 6 | 2026-09-07 | 864099a | Maquetar el encabezado y la navegación del catálogo |
| 7 | 2026-09-07 | e30e10d | corrige script y actualiza tabla de commits |
| 8 | 2026-09-07 | ead8a8c | Se agrega el titulo y el panel de filtros |
| 9 | 2026-09-07 | d355dc6 | Completar la estructura semántica del catálogo |
| 10 | 2026-09-07 | da96cd6 | Adicion textual al README |
| 11 | 2026-09-07 | 4a29c90 | Crear pantalla de detalle con niveles de visibilidad y formulario de solicitud |
| 12 | 2026-09-23 | 8007d07 | Corregir gitignore y renombrar catalago a catalogo |
| 13 | 2026-09-23 | 7c2b086 | Variables propias sobre Bootstrap y main.scss |
| 14 | 2026-09-25 | 1b896ff | feat(datos): usuarios de ejemplo para el perfil |
| 15 | 2026-09-25 | 1a937df | feat(js): modulo de validacion reutilizable |
| 16 | 2026-09-25 | 3b9a61a | feat(js): modulos nav y almacenamiento local |
| 17 | 2026-09-25 | 3391df2 | feat(datos): iniciativas, categorias y competencias en JSON |
| 18 | 2026-09-25 | 5588637 | feat(js): carga con fetch y estados de carga, error y vacio |
| 19 | 2026-09-25 | 42365fe | fix: agregar contenido faltante a scss y datos JSON |
| 20 | 2026-09-25 | bd9f1d7 | fix: corregir nombre de validacion.js |
| 21 | 2026-09-25 | da7cc9f | feat(home): pagina principal con explicacion del sistema |
| 22 | 2026-09-25 | ae9e2dd | feat(catalogo): tarjetas de iniciativas generadas desde datos |
| 23 | 2026-09-27 | ecc150a | style: estilos de navbar y compilacion de css |
| 24 | 2026-09-27 | 92034a6 | feat(catalogo): busqueda y filtros combinados con mensaje sin resultados |
| 25 | 2026-09-27 | 464c646 | feat(detalle): detalle desde datos y regla RN-03 de visibilidad |
| 26 | 2026-09-27 | df589e0 | feat(registro): formulario con campos de RF-I-INI-01 |
| 27 | 2026-09-27 | 5f283b0 | feat(registro): competencias dinamicas y validacion por campo |
| 28 | 2026-09-27 | 2613636 | feat(iniciativas): modificar y eliminar con modal de confirmacion |
| 29 | 2026-09-27 | 283333b | feat(perfil): pagina de perfil de usuario |
| 30 | 2026-09-27 | fbbfba9 | feat(solicitud): formulario de solicitud de participacion |
| 31 | 2026-09-27 | 93811f8 | fix(a11y): labels, alt y contraste en paginas propias |
| 32 | 2026-09-27 | 3407f7c | feat(nav): navbar de Bootstrap con menu colapsable generada desde nav.js |
| 33 | 2026-09-27 | ac79275 | feat(ui): Bootstrap en todas las pantallas, estilos Sass y CSS final |
| 34 | 2026-09-27 | cbe3849 | Entrega Final del Avance 1 |
| 35 | 2026-11-05 | dbaa04e | Preparar estructura del avance 2 |
| 36 | 2026-11-05 | fabd6d5 | Crear cliente React con Vite |
| 37 | 2026-11-05 | 619be49 | Migrar estilos y estructura visual del avance 1 |
| 38 | 2026-11-05 | 9aba611 | Configurar navegacion y rutas con React Router |
| 39 | 2026-11-06 | 39d22c4 | Configurar servicios y simulacion del cliente |
| 40 | 2026-11-06 | 46ebee2 | Implementar registro e inicio y cierre de sesion |
| 41 | 2026-11-06 | 86fced6 | Implementar perfiles y busqueda de usuarios |
| 42 | 2026-11-07 | dac17cf | Implementar catalogo de iniciativas en React |
| 43 | 2026-11-07 | 50c4375 | Implementar detalle de iniciativa |
| 44 | 2026-11-07 | 4acb875 | Preparar servicios y vista de desarrollo de Gustavo |
| 45 | 2026-11-07 | 9468319 | Implementar pantalla de mis solicitudes |
| 46 | 2026-11-07 | 73e080a | Implementar pantalla de solicitudes recibidas |
| 47 | 2026-11-07 | 3ef5e2f | Implementar pantalla de gestion del equipo |
| 48 | 2026-11-07 | 0fa8508 | Implementar formulario de conversion a proyecto |
| 49 | 2026-11-07 | bfa0291 | Implementar listado y detalle de proyectos |
| 50 | 2026-11-07 | 133687c | Mostrar informacion de repositorios desde GitHub |
| 51 | 2026-11-07 | 65bed79 | Crear coleccion de pruebas de la API |
| 52 | 2026-11-07 | e49b8d7 | Completar README y documentacion de entrega |
| 53 | 2026-11-08 | 86339f4 | Implementar creacion edicion y archivado de iniciativas |
| 54 | 2026-11-08 | 3fc9334 | Crear estructura del servidor y documentar contrato |
| 55 | 2026-11-08 | d1f6345 | Configurar MongoDB y modelos del sistema |
| 56 | 2026-11-08 | 0ee7af2 | Implementar registro y autenticacion segura |
| 57 | 2026-11-08 | 1c15ac9 | Implementar perfiles competencias y consultas de usuarios |
| 58 | 2026-11-08 | bbfdaf4 | Implementar gestion completa de iniciativas |
| 59 | 2026-11-08 | 6f356a5 | Implementar solicitudes del participante |
| 60 | 2026-11-08 | 749e3f5 | Implementar solicitudes recibidas y equipos |
| 61 | 2026-11-08 | 2c66caa | Implementar conversion y consulta de proyectos |
| 62 | 2026-11-08 | 08a03bf | Agregar carga de datos de prueba |
| 63 | 2026-11-08 | 9fa19f6 | Completar validaciones y documentacion del servidor |
| 64 | 2026-11-08 | ffc9d02 | Rename to Estructura del avance 2 |
| 65 | 2026-11-08 | 84d65a5 | Integrar el cliente con la API real |
| 66 | 2026-11-19 | 94f17df | Se agregó la investigacion efcore de tarea 3 |
| 67 | 2026-11-22 | 07607f1 | Punto 2 de la tarea 3 agregado |
| 68 | 2026-11-22 | d315db5 | Respeta integrantes del equipo al eliminar una iniciativa |
| 69 | 2026-11-23 | c74dadc | Revisar diseno Tarea 3 contra contrato y completar migracion y consultas |
| 70 | 2026-11-24 | 6b03c19 | Integrar la corrección de Jorge y cerrar el diseño de Tarea 3 |
| 71 | 2026-12-08 | 804c458 | Conservar el servidor Express en servidor-js |
| 72 | 2026-12-08 | 8ca41e6 | Migrar autenticación, iniciativas y solicitudes a ASP.NET Core |
| 73 | 2026-12-08 | 9b32696 | Documentar la demostración y las respuestas de Entrega 3 |
| 74 | 2026-12-08 | c511b91 | Preparar la sesión SQL para crear el índice de solicitudes pendientes |
| 75 | 2026-12-08 | caaf967 | Registrar la verificación de Entrega 3 con SQL Server 2022 |

<!-- FIN TABLA COMMITS -->

## Actualizar la tabla histórica de commits

El script existente puede regenerar la tabla desde el historial. Se ejecuta desde la raíz en Git Bash y sus cambios se revisan antes de incluirlos en un commit:

```bash
bash herramientas/tabla-commits.sh
git diff -- README.md
```

El script solo puede incluir commits ya existentes. El commit que guarda su actualización no aparecerá hasta la próxima regeneración.

## Revisión de Tarea 3

Los cuatro documentos de diseño se revisaron contra el contrato y el servidor del commit 07607f1. Se corrigieron el filtro de eliminación con integrantes adicionales, las consultas de página sin Id fijos, la conservación de timestamps/orden y las explicaciones de EF Core. La Parte B sigue siendo diseño documental: no se agrega un servidor C# ni se ejecutan las consultas del proyecto. El archivo investigacion-efcore.md se acompaña de una versión de lectura de dos páginas.
