using InnovationHub.Modelos;
using Microsoft.EntityFrameworkCore;

namespace InnovationHub.Datos;

public class HubContext(DbContextOptions<HubContext> options) : DbContext(options)
{
    public DbSet<Usuario> Usuarios => Set<Usuario>();
    public DbSet<UsuarioCompetencia> UsuarioCompetencias => Set<UsuarioCompetencia>();
    public DbSet<Sesion> Sesiones => Set<Sesion>();
    public DbSet<Competencia> Competencias => Set<Competencia>();
    public DbSet<Categoria> Categorias => Set<Categoria>();
    public DbSet<Iniciativa> Iniciativas => Set<Iniciativa>();
    public DbSet<IniciativaCompetencia> IniciativaCompetencias => Set<IniciativaCompetencia>();
    public DbSet<EtiquetaIniciativa> EtiquetasIniciativa => Set<EtiquetaIniciativa>();
    public DbSet<MiembroEquipo> MiembrosEquipo => Set<MiembroEquipo>();
    public DbSet<RetiroEquipo> RetirosEquipo => Set<RetiroEquipo>();
    public DbSet<Solicitud> Solicitudes => Set<Solicitud>();
    public DbSet<SolicitudCompetencia> SolicitudCompetencias => Set<SolicitudCompetencia>();

    protected override void OnModelCreating(ModelBuilder modelo)
    {
        modelo.UseCollation("Latin1_General_100_BIN2");

        var usuarios = modelo.Entity<Usuario>();
        usuarios.Property(u => u.Id).HasMaxLength(32);
        usuarios.Property(u => u.Correo).HasMaxLength(254);
        usuarios.HasIndex(u => u.Correo).IsUnique();
        usuarios.Property(u => u.Nombre).HasMaxLength(100);
        usuarios.Property(u => u.PrimerApellido).HasMaxLength(100);
        usuarios.Property(u => u.SegundoApellido).HasMaxLength(100);
        usuarios.Property(u => u.TipoMiembro).HasMaxLength(20);
        usuarios.Property(u => u.Carrera).HasMaxLength(150);
        usuarios.Property(u => u.Hash).HasMaxLength(256);
        usuarios.Property(u => u.Descripcion).HasMaxLength(1000);
        usuarios.Property(u => u.Portafolio).HasMaxLength(300);
        usuarios.ToTable(t => t.HasCheckConstraint("CK_Usuarios_TipoMiembro",
            "TipoMiembro IN (N'estudiante', N'docente', N'administrativo')"));

        var sesiones = modelo.Entity<Sesion>();
        sesiones.Property(s => s.Id).HasMaxLength(64);
        sesiones.HasIndex(s => s.Expira);

        var competencias = modelo.Entity<Competencia>();
        competencias.Property(c => c.Id).HasMaxLength(100);
        competencias.Property(c => c.Nombre).HasMaxLength(100);
        competencias.Property(c => c.Categoria).HasMaxLength(100);
        competencias.HasData(new[]
        {
            "JavaScript", "React", "Node.js", "Diseño de interfaces", "Bases de datos",
            "Gestión de proyectos", "Redacción", "Marketing digital", "Análisis de datos", "Fotografía"
        }.Select(nombre => new Competencia { Id = nombre, Nombre = nombre, Categoria = "Colaboración" }));

        var categorias = modelo.Entity<Categoria>();
        categorias.Property(c => c.Id).HasMaxLength(100);
        categorias.Property(c => c.Nombre).HasMaxLength(100);
        categorias.HasData(new[]
        {
            "Tecnología", "Educación", "Sostenibilidad", "Impacto social", "Negocios y emprendimiento",
            "Salud y bienestar", "Cultura y creatividad", "Otro", "Salud", "Medio ambiente",
            "Gestión comunitaria", "Emprendimiento"
        }.Select(nombre => new Categoria { Id = nombre, Nombre = nombre }));

        var iniciativas = modelo.Entity<Iniciativa>();
        iniciativas.Property(i => i.Id).HasMaxLength(32);
        iniciativas.Property(i => i.Titulo).HasMaxLength(80);
        iniciativas.Property(i => i.Tipo).HasMaxLength(10);
        iniciativas.Property(i => i.Resumen).HasMaxLength(200);
        iniciativas.Property(i => i.Descripcion).HasMaxLength(1000);
        iniciativas.Property(i => i.Problema).HasMaxLength(500);
        iniciativas.Property(i => i.Beneficiarios).HasMaxLength(150);
        iniciativas.Property(i => i.Visibilidad).HasMaxLength(20);
        iniciativas.Property(i => i.Estado).HasMaxLength(30);
        iniciativas.Property(i => i.Version).IsConcurrencyToken();
        iniciativas.HasOne(i => i.Propietario).WithMany().HasForeignKey(i => i.PropietarioId)
            .OnDelete(DeleteBehavior.Restrict);
        iniciativas.HasOne(i => i.Categoria).WithMany().HasForeignKey(i => i.CategoriaId)
            .OnDelete(DeleteBehavior.Restrict);
        iniciativas.ToTable(t =>
        {
            t.HasCheckConstraint("CK_Iniciativas_Participantes", "ParticipantesEstimados BETWEEN 1 AND 50");
            t.HasCheckConstraint("CK_Iniciativas_Tipo", "Tipo IN (N'Idea', N'Necesidad', N'Reto')");
            t.HasCheckConstraint("CK_Iniciativas_Visibilidad",
                "Visibilidad IN (N'publica', N'institucional', N'restringida', N'privada')");
            t.HasCheckConstraint("CK_Iniciativas_Estado",
                "Estado IN (N'Borrador', N'Publicada', N'En formación de equipo', N'Convertida', N'Archivada')");
        });

        var solicitudes = modelo.Entity<Solicitud>();
        solicitudes.Property(s => s.Id).HasMaxLength(32);
        solicitudes.Property(s => s.Mensaje).HasMaxLength(2000);
        solicitudes.Property(s => s.Disponibilidad).HasMaxLength(300);
        solicitudes.Property(s => s.RolSolicitado).HasMaxLength(100);
        solicitudes.Property(s => s.Version).IsConcurrencyToken();
        solicitudes.Property(s => s.Estado).HasMaxLength(10);
        solicitudes.Property(s => s.Respuesta).HasMaxLength(2000);
        solicitudes.HasOne(s => s.Iniciativa).WithMany(i => i.Solicitudes).HasForeignKey(s => s.IniciativaId)
            .OnDelete(DeleteBehavior.Restrict);
        solicitudes.HasOne(s => s.Solicitante).WithMany().HasForeignKey(s => s.SolicitanteId)
            .OnDelete(DeleteBehavior.Restrict);
        solicitudes.HasIndex(s => new { s.IniciativaId, s.SolicitanteId }).IsUnique().HasFilter("Estado = 'pendiente'");
        solicitudes.HasIndex(s => new { s.SolicitanteId, s.FechaCreacion });
        solicitudes.HasIndex(s => new { s.IniciativaId, s.FechaCreacion });
        solicitudes.ToTable(t => t.HasCheckConstraint("CK_Solicitudes_Estado",
            "Estado IN (N'pendiente', N'aceptada', N'rechazada', N'cancelada')"));

        var usuarioCompetencias = modelo.Entity<UsuarioCompetencia>();
        usuarioCompetencias.HasKey(c => new { c.UsuarioId, c.CompetenciaId });
        usuarioCompetencias.HasOne(c => c.Competencia).WithMany().OnDelete(DeleteBehavior.Restrict);

        var iniciativaCompetencias = modelo.Entity<IniciativaCompetencia>();
        iniciativaCompetencias.HasKey(c => new { c.IniciativaId, c.CompetenciaId });
        iniciativaCompetencias.HasOne(c => c.Competencia).WithMany().OnDelete(DeleteBehavior.Restrict);

        var solicitudCompetencias = modelo.Entity<SolicitudCompetencia>();
        solicitudCompetencias.HasKey(c => new { c.SolicitudId, c.CompetenciaId });
        solicitudCompetencias.HasOne(c => c.Competencia).WithMany().OnDelete(DeleteBehavior.Restrict);

        var etiquetas = modelo.Entity<EtiquetaIniciativa>();
        etiquetas.HasKey(e => new { e.IniciativaId, e.Texto });
        etiquetas.Property(e => e.Texto).HasMaxLength(20);

        var equipo = modelo.Entity<MiembroEquipo>();
        equipo.HasKey(m => new { m.IniciativaId, m.UsuarioId });
        equipo.Property(m => m.Rol).HasMaxLength(100);
        equipo.HasOne(m => m.Usuario).WithMany().OnDelete(DeleteBehavior.Restrict);

        var retiros = modelo.Entity<RetiroEquipo>();
        retiros.HasOne(r => r.Iniciativa).WithMany().OnDelete(DeleteBehavior.Restrict);
        retiros.HasOne(r => r.Usuario).WithMany().OnDelete(DeleteBehavior.Restrict);

        foreach (var tipo in modelo.Model.GetEntityTypes())
        {
            foreach (var propiedad in tipo.GetProperties())
            {
                if (propiedad.ClrType == typeof(DateTime) || propiedad.ClrType == typeof(DateTime?))
                    propiedad.SetValueConverter(new Microsoft.EntityFrameworkCore.Storage.ValueConversion.ValueConverter<DateTime, DateTime>(
                        fecha => fecha, fecha => DateTime.SpecifyKind(fecha, DateTimeKind.Utc)));
            }
        }
    }
}
