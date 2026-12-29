using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PublicaPlus.ConsolidacaoRevisaoLembretes.Service.Domain.Lembretes;
using PublicaPlus.SharedKernel.Domain.Identidade;

namespace PublicaPlus.ConsolidacaoRevisaoLembretes.Service.Syntactic.Persistencia.Configurations;

public sealed class LembreteConfiguration : IEntityTypeConfiguration<Lembrete>
{
    public void Configure(EntityTypeBuilder<Lembrete> builder)
    {
        builder.ToTable("lembretes");

        builder.HasKey(l => l.Id);

        builder.Property(l => l.Id)
            .HasColumnName("id")
            .HasConversion(
                id => id.Valor,
                valor => LembreteId.De(valor))
            .ValueGeneratedNever();

        builder.Property(l => l.AlunoId)
            .HasColumnName("aluno_id")
            .HasConversion(
                id => id.Valor,
                valor => AlunoId.De(valor))
            .IsRequired();

        builder.Property(l => l.Titulo)
            .HasColumnName("titulo")
            .HasMaxLength(200)
            .IsRequired();

        builder.Property(l => l.Descricao)
            .HasColumnName("descricao")
            .HasMaxLength(1000)
            .IsRequired();

        builder.Property(l => l.Tipo)
            .HasColumnName("tipo")
            .HasMaxLength(50)
            .HasConversion(
                tipo => tipo.Codigo,
                codigo => TipoLembrete.De(codigo))
            .IsRequired();

        builder.Property(l => l.AgendadoPara)
            .HasColumnName("agendado_para")
            .IsRequired();

        builder.Property(l => l.Concluido)
            .HasColumnName("concluido")
            .IsRequired();

        builder.Property(l => l.CriadoEm)
            .HasColumnName("criado_em")
            .IsRequired();

        builder.Property(l => l.AtualizadoEm)
            .HasColumnName("atualizado_em");

        builder.Ignore(l => l.EventosEmitidos);
    }
}
