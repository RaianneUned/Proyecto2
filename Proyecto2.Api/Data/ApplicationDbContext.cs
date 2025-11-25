using Microsoft.EntityFrameworkCore;
using Proyecto2.Models;

namespace Proyecto2.Data;

public class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : DbContext(options)
{
    public DbSet<Docente> Docentes => Set<Docente>();
    public DbSet<Cuatrimestre> Cuatrimestres => Set<Cuatrimestre>();
    public DbSet<Curso> Cursos => Set<Curso>();
    public DbSet<Estudiante> Estudiantes => Set<Estudiante>();
    public DbSet<EstudianteCurso> EstudianteCursos => Set<EstudianteCurso>();
    public DbSet<Evaluacion> Evaluaciones => Set<Evaluacion>();
    public DbSet<Role> Roles => Set<Role>();
    public DbSet<Permission> Permissions => Set<Permission>();
    public DbSet<RolePermission> RolePermissions => Set<RolePermission>();
    public DbSet<DocenteRole> DocenteRoles => Set<DocenteRole>();
    public DbSet<RoleChangeLog> RoleChangeLogs => Set<RoleChangeLog>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();
    public DbSet<CursoHorario> CursoHorarios => Set<CursoHorario>();
    public DbSet<CursoDocente> CursoDocentes => Set<CursoDocente>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Docente>(entity =>
        {
            entity.HasKey(d => d.Id);
            entity.HasIndex(d => d.UserName).IsUnique();
            entity.HasIndex(d => d.EstudianteId).IsUnique();
            entity.Property(d => d.UserName).IsRequired().HasMaxLength(256);
            entity.Property(d => d.PasswordHash).IsRequired().HasMaxLength(512);
            entity.Property(d => d.Email).HasMaxLength(256);
            entity.Property(d => d.LockoutEndUtc);

            entity.HasOne(d => d.Estudiante)
                .WithOne(e => e.Usuario)
                .HasForeignKey<Docente>(d => d.EstudianteId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Cuatrimestre>(entity =>
        {
            entity.HasKey(c => c.Id);
            entity.HasIndex(c => new { c.Anio, c.Nombre }).IsUnique();
            entity.Property(c => c.Nombre).IsRequired().HasMaxLength(100);
        });

        modelBuilder.Entity<Curso>(entity =>
        {
            entity.HasKey(c => c.Id);
            entity.HasIndex(c => new { c.CuatrimestreId, c.Codigo }).IsUnique();
            entity.HasIndex(c => c.Codigo).IsUnique();
            entity.Property(c => c.Codigo).IsRequired().HasMaxLength(20);
            entity.Property(c => c.Nombre).IsRequired().HasMaxLength(200);
            entity.Property(c => c.Descripcion).IsRequired().HasMaxLength(500);
            entity.Property(c => c.Creditos).HasDefaultValue(0);

            entity.HasOne(c => c.Cuatrimestre)
                .WithMany(q => q.Cursos)
                .HasForeignKey(c => c.CuatrimestreId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(c => c.CreadoPor)
                .WithMany(d => d.CursosCreados)
                .HasForeignKey(c => c.CreadoPorId)
                .OnDelete(DeleteBehavior.SetNull);

            entity.HasOne(c => c.ActualizadoPor)
                .WithMany()
                .HasForeignKey(c => c.ActualizadoPorId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<CursoHorario>(entity =>
        {
            entity.HasKey(h => h.Id);
            entity.Property(h => h.Dia).IsRequired();
            entity.Property(h => h.HoraInicio).IsRequired();
            entity.Property(h => h.HoraFin).IsRequired();

            entity.HasOne(h => h.Curso)
                .WithMany(c => c.Horarios)
                .HasForeignKey(h => h.CursoId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<CursoDocente>(entity =>
        {
            entity.HasKey(cd => new { cd.CursoId, cd.DocenteId });

            entity.HasOne(cd => cd.Curso)
                .WithMany(c => c.DocentesAsignados)
                .HasForeignKey(cd => cd.CursoId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(cd => cd.Docente)
                .WithMany(d => d.CursosAsignados)
                .HasForeignKey(cd => cd.DocenteId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Estudiante>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.HasIndex(e => e.Identificacion).IsUnique();
            entity.HasIndex(e => e.Email).IsUnique();
            entity.Property(e => e.Nombre).IsRequired().HasMaxLength(50);
            entity.Property(e => e.Apellidos).IsRequired().HasMaxLength(80);
            entity.Property(e => e.Identificacion).IsRequired().HasMaxLength(20);
            entity.Property(e => e.Email).IsRequired().HasMaxLength(120);
            entity.Property(e => e.Provincia).IsRequired().HasMaxLength(60);
            entity.Property(e => e.Canton).IsRequired().HasMaxLength(60);
            entity.Property(e => e.Distrito).IsRequired().HasMaxLength(60);

            entity.HasOne(e => e.Cuatrimestre)
                .WithMany(c => c.Estudiantes)
                .HasForeignKey(e => e.CuatrimestreId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<EstudianteCurso>(entity =>
        {
            entity.HasKey(ec => new { ec.EstudianteId, ec.CursoId });

            entity.HasOne(ec => ec.Estudiante)
                .WithMany(e => e.EstudianteCursos)
                .HasForeignKey(ec => ec.EstudianteId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(ec => ec.Curso)
                .WithMany(c => c.EstudianteCursos)
                .HasForeignKey(ec => ec.CursoId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Evaluacion>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.HasIndex(e => new { e.EstudianteId, e.CursoId, e.CuatrimestreId }).IsUnique();
            entity.Property(e => e.TipoParticipacion).IsRequired().HasMaxLength(100);
            entity.Property(e => e.Estado).IsRequired().HasMaxLength(30);
            entity.Property(e => e.Observaciones).HasMaxLength(1000);
            entity.Property(e => e.Nota).HasPrecision(5, 2);

            entity.HasOne(e => e.Estudiante)
                .WithMany(s => s.Evaluaciones)
                .HasForeignKey(e => e.EstudianteId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(e => e.Curso)
                .WithMany(c => c.Evaluaciones)
                .HasForeignKey(e => e.CursoId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(e => e.Cuatrimestre)
                .WithMany(q => q.Evaluaciones)
                .HasForeignKey(e => e.CuatrimestreId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(e => e.Docente)
                .WithMany(d => d.Evaluaciones)
                .HasForeignKey(e => e.DocenteId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Role>(entity =>
        {
            entity.HasKey(r => r.Id);
            entity.HasIndex(r => r.Name).IsUnique();
            entity.Property(r => r.Name).IsRequired().HasMaxLength(120);
            entity.Property(r => r.Description).HasMaxLength(256);
        });

        modelBuilder.Entity<Permission>(entity =>
        {
            entity.HasKey(p => p.Id);
            entity.HasIndex(p => p.Code).IsUnique();
            entity.Property(p => p.Code).IsRequired().HasMaxLength(100);
            entity.Property(p => p.Name).IsRequired().HasMaxLength(150);
            entity.Property(p => p.Description).HasMaxLength(256);
        });

        modelBuilder.Entity<RolePermission>(entity =>
        {
            entity.HasKey(rp => new { rp.RoleId, rp.PermissionId });

            entity.HasOne(rp => rp.Role)
                .WithMany(r => r.RolePermissions)
                .HasForeignKey(rp => rp.RoleId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(rp => rp.Permission)
                .WithMany(p => p.RolePermissions)
                .HasForeignKey(rp => rp.PermissionId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<DocenteRole>(entity =>
        {
            entity.HasKey(dr => new { dr.DocenteId, dr.RoleId });

            entity.HasOne(dr => dr.Docente)
                .WithMany(d => d.DocenteRoles)
                .HasForeignKey(dr => dr.DocenteId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(dr => dr.Role)
                .WithMany(r => r.DocenteRoles)
                .HasForeignKey(dr => dr.RoleId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<RoleChangeLog>(entity =>
        {
            entity.HasKey(log => log.Id);
            entity.Property(log => log.ActorUserName).HasMaxLength(256);
            entity.Property(log => log.TargetUserName).IsRequired().HasMaxLength(256);
            entity.Property(log => log.Details).HasMaxLength(500);
        });

        modelBuilder.Entity<AuditLog>(entity =>
        {
            entity.HasKey(a => a.Id);
            entity.Property(a => a.UsuarioNombre).HasMaxLength(256);
            entity.Property(a => a.Accion).HasMaxLength(200);
            entity.Property(a => a.Modulo).HasMaxLength(200);
            entity.Property(a => a.IpAddress).HasMaxLength(100);
            entity.Property(a => a.Descripcion).HasMaxLength(500);
        });
    }
}
