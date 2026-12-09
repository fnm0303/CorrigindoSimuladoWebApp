using CorrigindoSimuladoWebApp.Modulos.Alunos.Dominio;
using CorrigindoSimuladoWebApp.Modulos.Correcoes.Dominio;
using CorrigindoSimuladoWebApp.Modulos.Provas.Dominio;
using CorrigindoSimuladoWebApp.Modulos.Turmas.Dominio;
using Microsoft.EntityFrameworkCore;

namespace CorrigindoSimuladoWebApp.Compartilhado.Infraestrutura.Banco;

public sealed class ContextoBanco : DbContext
{
    public ContextoBanco(DbContextOptions<ContextoBanco> options) : base(options)
    {
    }

    public DbSet<Turma> Turmas => Set<Turma>();
    public DbSet<Aluno> Alunos => Set<Aluno>();
    public DbSet<Prova> Provas => Set<Prova>();
    public DbSet<Correcao> Correcoes => Set<Correcao>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Turma>(turma =>
        {
            turma.ToTable("Turmas");
            turma.HasKey(t => t.Id);

            turma.Property(t => t.Nome)
                .HasMaxLength(150)
                .IsRequired();

            turma.Property(t => t.Curso)
                .HasConversion<int>()
                .IsRequired();

            turma.Property(t => t.AnoLetivo)
                .IsRequired();
        });

        modelBuilder.Entity<Aluno>(aluno =>
        {
            aluno.ToTable("Alunos");
            aluno.HasKey(a => a.Id);

            aluno.Property(a => a.Nome)
                .HasMaxLength(200)
                .IsRequired();

            aluno.Property(a => a.NumeroDeMatricula)
                .IsRequired();

            aluno.HasOne(a => a.Turma)
                .WithMany()
                .HasForeignKey("TurmaId")
                .OnDelete(DeleteBehavior.Restrict);

            aluno.HasIndex("TurmaId", nameof(Aluno.NumeroDeMatricula));
        });

        modelBuilder.Entity<Prova>(prova =>
        {
            prova.ToTable("Provas");
            prova.HasKey(p => p.Id);

            prova.Property(p => p.Nome)
                .HasMaxLength(150)
                .IsRequired();

            prova.Property(p => p.QuantidadeQuestoes)
                .IsRequired();

            prova.Property(p => p.GabaritoCorreto)
                .HasMaxLength(100)
                .IsRequired();

            prova.HasOne(p => p.Turma)
                .WithMany()
                .HasForeignKey("TurmaId")
                .OnDelete(DeleteBehavior.Restrict);

            prova.HasIndex("TurmaId");
        });

        modelBuilder.Entity<Correcao>(correcao =>
        {
            correcao.ToTable("Correcoes");
            correcao.HasKey(c => c.Id);

            correcao.Property(c => c.GabaritoAluno)
                .HasMaxLength(100)
                .IsRequired();

            correcao.Property(c => c.NumeroAcertos)
                .IsRequired();

            correcao.HasOne(c => c.Prova)
                .WithMany()
                .HasForeignKey("ProvaId")
                .OnDelete(DeleteBehavior.Restrict);

            correcao.HasOne(c => c.Aluno)
                .WithMany()
                .HasForeignKey("AlunoId")
                .OnDelete(DeleteBehavior.Restrict);

            // Impede duas correções do mesmo aluno na mesma prova.
            correcao.HasIndex("ProvaId", "AlunoId")
                .IsUnique();
        });
    }
}
