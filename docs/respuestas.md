# Innovation Hub · Preguntas de la entrega final

SOFT-12 · Programación Web Avanzada · SCV2 · III cuatrimestre 2026

David Navarro, Jorge García Núñez y Gustavo Morera

## 1. Arquitectura de una petición de creación

Para solicitar participar en una iniciativa, React envía el mensaje, las competencias, la disponibilidad y el rol a `POST /api/initiatives/{id}/requests`. ASP.NET Core comprueba la cookie de sesión y establece el usuario en el contexto de la petición. El controlador lee el JSON como un DTO y entrega al servicio el ID de la ruta y el actor autenticado. El código 201 describe la creación de la solicitud y su cuerpo contiene la representación que usa React.

```csharp
[HttpPost("/api/initiatives/{id}/requests")]
public async Task<IActionResult> Crear(string id, CancellationToken ct) =>
    StatusCode(201, await solicitudes.Crear(id, await Cuerpo<FormularioSolicitudDto>(ct), Actor, ct));
```

[Servidor .NET · SolicitudesController.cs](../servidor-net/Controllers/SolicitudesController.cs)

```csharp
public record FormularioSolicitudDto(string? Mensaje, string[]? Competencias, string? Disponibilidad, string? RolSolicitado);
```

[Servidor .NET · Contrato.cs](../servidor-net/Dtos/Contrato.cs)

El servicio valida los campos y consulta la iniciativa. Comprueba la visibilidad, el estado, la pertenencia al equipo y las solicitudes pendientes antes de guardar. La identidad de la nueva fila proviene de la sesión. Si dos escrituras compiten, la versión de la iniciativa ayuda a detectar el conflicto. Después de guardar, el servicio consulta la representación de salida.

```csharp
iniciativa.Version = Guid.NewGuid();
db.Solicitudes.Add(solicitud);
await db.SaveChangesAsync(ct);
return await Consultar(solicitud.Id, actor, ct);
```

[Servidor .NET · SolicitudesServicio.cs](../servidor-net/Servicios/SolicitudesServicio.cs)

```csharp
public DbSet<Solicitud> Solicitudes => Set<Solicitud>();
public DbSet<SolicitudCompetencia> SolicitudCompetencias => Set<SolicitudCompetencia>();
```

El contexto traduce las operaciones de EF a SQL Server y guarda la solicitud junto con sus filas de competencias. El controlador recibe un `SolicitudDto`, que ASP.NET Core serializa a JSON. Cuando una regla falla, el servidor devuelve el código HTTP y el objeto de error que espera el cliente. [Servidor .NET · HubContext.cs](../servidor-net/Datos/HubContext.cs)

## 2. Relación entre iniciativas y solicitudes en Entity Framework

Una iniciativa puede recibir muchas solicitudes. La columna `IniciativaId` es obligatoria en `Solicitudes`, y la clave foránea protege el historial frente a una eliminación física de la iniciativa.

```sql
CONSTRAINT [FK_Solicitudes_Iniciativas_IniciativaId] FOREIGN KEY ([IniciativaId]) REFERENCES [Iniciativas] ([Id]) ON DELETE NO ACTION,
```

[Servidor .NET · Esquema de SQL Server](../servidor-net/sql/01-esquema-y-catalogos.sql)

```csharp
public Iniciativa Iniciativa { get; set; } = null!;
```

[Servidor .NET · Solicitud.cs](../servidor-net/Modelos/Solicitud.cs)

```csharp
public ICollection<Solicitud> Solicitudes { get; } = [];
```

[Servidor .NET · Iniciativa.cs](../servidor-net/Modelos/Iniciativa.cs)

```csharp
solicitudes.HasOne(s => s.Iniciativa).WithMany(i => i.Solicitudes).HasForeignKey(s => s.IniciativaId)
    .OnDelete(DeleteBehavior.Restrict);
```

[Servidor .NET · HubContext.cs](../servidor-net/Datos/HubContext.cs)

```csharp
var consulta = scope == "mine" ? db.Solicitudes.Where(s => s.SolicitanteId == actor)
    : db.Solicitudes.Where(s => s.Iniciativa.PropietarioId == actor);
```

Para ver solicitudes recibidas, EF une `Solicitudes` con `Iniciativas` por la clave foránea y filtra con `WHERE PropietarioId = @actor`. La construcción de `consulta` prepara la expresión LINQ. La llamada a `CountAsync` ejecuta el conteo. `ToListAsync` ejecuta la página ordenada por fecha de creación e ID, con `Skip` y `Take` traducidos a `OFFSET` y `FETCH`. EF lee las relaciones que necesita para formar los DTO de esa página. [Consulta de solicitudes](../servidor-net/Servicios/SolicitudesServicio.cs) · [Paginación del contrato](../servidor-net/Servicios/ContratoHttp.cs)

```csharp
solicitud.Estado = estado;
solicitud.Version = Guid.NewGuid();
solicitud.FechaDecision = DateTime.UtcNow;
if (estado != "cancelada") solicitud.Respuesta = respuesta;
iniciativa.Version = Guid.NewGuid();

await db.SaveChangesAsync(ct);
```

La decisión recupera la solicitud y su iniciativa con `FindAsync`. EF conserva los valores originales de las entidades en el rastreador de cambios. Al guardar, detecta las propiedades modificadas, incluye la versión original en la condición del `UPDATE` e inserta el nuevo miembro cuando la decisión fue aceptar. La decisión y la incorporación se confirman juntas. Una versión desactualizada provoca un conflicto y se revierte la escritura. [Servidor .NET · SolicitudesServicio.cs](../servidor-net/Servicios/SolicitudesServicio.cs)

## 3. Entidad y DTO de la misma operación

Estos campos de `Solicitud` ilustran lo que EF necesita para guardar una solicitud y navegar sus relaciones.

```csharp
public string Id { get; set; } = Guid.NewGuid().ToString("N");
public required string IniciativaId { get; set; }
public required string SolicitanteId { get; set; }
public required string Mensaje { get; set; }
public required string Disponibilidad { get; set; }
public required string RolSolicitado { get; set; }
public string Estado { get; set; } = "pendiente";
public Guid Version { get; set; } = Guid.NewGuid();
public DateTime FechaCreacion { get; set; } = DateTime.UtcNow;
public DateTime? FechaDecision { get; set; }
public string Respuesta { get; set; } = "";
public Iniciativa Iniciativa { get; set; } = null!;
public Usuario Solicitante { get; set; } = null!;
public ICollection<SolicitudCompetencia> Competencias { get; } = [];
```

[Servidor .NET · Solicitud.cs](../servidor-net/Modelos/Solicitud.cs)

```csharp
public record FormularioSolicitudDto(string? Mensaje, string[]? Competencias, string? Disponibilidad, string? RolSolicitado);
public record DecisionSolicitudDto(string? Estado, string? Respuesta);
public record SolicitudDto(string Id, string IniciativaId, ReferenciaIniciativaDto Iniciativa, string SolicitanteId,
    string SolicitanteNombre, string Mensaje, string[] Competencias, string Disponibilidad, string RolSolicitado,
    string Estado, DateTime FechaCreacion, DateTime? FechaDecision, string Respuesta);
```

[Servidor .NET · Contrato.cs](../servidor-net/Dtos/Contrato.cs)

El formulario de creación y edición admite solo los datos que el solicitante puede cambiar. La API asigna el ID, toma la iniciativa de la ruta y obtiene el solicitante de la sesión. El estado y la respuesta se modifican por la ruta de decisión con las reglas de cada actor. El resultado agrega el estado, las fechas, el nombre del solicitante y una referencia resumida a la iniciativa. El `Select` de `Proyectar` convierte las filas intermedias a un arreglo de nombres y `Presentar` sustituye una iniciativa oculta por una referencia neutral. La versión de concurrencia es interna. Exponer la entidad directamente acoplaría el JSON a la persistencia y podría serializar un grafo con campos privados del usuario, como su correo o el hash. [Servidor .NET · SolicitudesServicio.cs](../servidor-net/Servicios/SolicitudesServicio.cs)

## 4. Uso de records

```csharp
public record RegistroDto(string? Nombre, string? PrimerApellido, string? SegundoApellido, string? Correo,
    string? Contrasena, string? ConfirmacionContrasena, string? TipoMiembro, string? Carrera, bool? AceptaTerminos);
public record AccesoDto(string? Correo, string? Contrasena);
```

[Servidor .NET · Contrato.cs](../servidor-net/Dtos/Contrato.cs)

Los dos records agrupan los valores de una petición y se consumen como una unidad. La declaración posicional genera el constructor, propiedades públicas `init`, `Deconstruct`, igualdad y hash basados en los componentes y una representación de texto. También permite construir una copia con `with`. Las propiedades se pueden asignar durante la inicialización y quedan fijas después. Esa inmutabilidad es superficial. Por ejemplo, un arreglo contenido en otro record aún puede cambiar sus elementos. Como el `ToString()` generado puede incluir el contenido, los DTO de credenciales se usan en la petición y se mantienen fuera de los logs.

Las entidades del proyecto son clases mutables con identidad por su clave primaria. EF las rastrea en el contexto mientras el servicio cambia sus propiedades y relaciones. Por ejemplo, al aceptar una solicitud modifica `Estado`, asigna `FechaDecision` y agrega un miembro al equipo de la iniciativa. La igualdad por valores que generan los records sería poco apropiada para tratar dos entidades diferentes con datos coincidentes. [Servidor .NET · Solicitud.cs](../servidor-net/Modelos/Solicitud.cs) · [Servidor .NET · SolicitudesServicio.cs](../servidor-net/Servicios/SolicitudesServicio.cs)

## 5. Comparación de Express/MongoDB y ASP.NET Core/SQL Server

En los dos servidores, aceptar la solicitud agrega al usuario al equipo y actualiza el estado. Express abre una transacción de MongoDB, obtiene la solicitud y usa `bloquearIniciativa` para coordinar escrituras concurrentes. Estas líneas modifican el arreglo de miembros dentro del documento de iniciativa y guardan el cambio con la misma sesión de MongoDB.

```js
iniciativa.equipo.push({ usuarioId: solicitud.solicitanteId, rol: solicitud.rolSolicitado }); // Registra automaticamente rol y fecha de incorporacion.
iniciativa.estado = 'En formación de equipo'; // Refleja que la iniciativa ya esta conformando su equipo.
await iniciativa.save({ session: sesion }); // Guarda el miembro dentro de la misma transaccion que la decision.
```

[Servidor Express · solicitudes.js](../servidor-js/src/servicios/solicitudes.js)

```csharp
iniciativa.Equipo.Add(new() { IniciativaId = iniciativa.Id, UsuarioId = solicitud.SolicitanteId, Rol = solicitud.RolSolicitado });
iniciativa.Estado = "En formación de equipo";
iniciativa.FechaModificacion = DateTime.UtcNow;
```

En .NET, la colección `Equipo` representa filas de `MiembrosEquipo`. La PK compuesta permite una membresía por iniciativa y usuario. Sus FKs apuntan a `Iniciativas` y `Usuarios`. EF detecta el nuevo miembro y los cambios de las entidades rastreadas y envía las escrituras en una transacción al llamar a `SaveChangesAsync`. El servicio continúa siendo responsable de comprobar cupos, permisos y transiciones. Express coordina esas escrituras con su sesión y su rutina de bloqueo, mientras que EF también incorpora la versión original a los `UPDATE` para detectar modificaciones concurrentes. [Servidor .NET · SolicitudesServicio.cs](../servidor-net/Servicios/SolicitudesServicio.cs) · [Servidor .NET · Esquema de SQL Server](../servidor-net/sql/01-esquema-y-catalogos.sql)

MongoDB permite leer el equipo embebido junto con la iniciativa en una sola lectura del documento. El ID de usuario que vive en ese arreglo es una referencia cuya consistencia controla el servicio. La versión relacional permite validar esa referencia y la membresía única con restricciones de la base. Consultar el equipo con los perfiles exige combinar tablas, y convertir el esquema en una base nueva requiere ejecutar el script versionado. Ambas implementaciones conservan el historial de solicitudes con las mismas reglas de autorización.
