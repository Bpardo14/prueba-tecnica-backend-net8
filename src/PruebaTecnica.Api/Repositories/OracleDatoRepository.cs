using System.Data;
using System.Data.Common;
using Oracle.ManagedDataAccess.Client;
using Oracle.ManagedDataAccess.Types;
using PruebaTecnica.Api.Configuration;
using PruebaTecnica.Api.Models;

namespace PruebaTecnica.Api.Repositories;

public sealed class OracleDatoRepository : IDatoRepository
{
    private readonly OracleConnectionFactory _connectionFactory;

    public OracleDatoRepository(
        OracleConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    // LISTAR REGISTROS PAGINADOS
    public async Task<(IReadOnlyList<Dato> Datos, long TotalRegistros)>
        ListarAsync(
            int pagina,
            CancellationToken cancellationToken)
    {
        using var connection = _connectionFactory.CreateConnection();

        await connection.OpenAsync(cancellationToken);

        using var command = CrearComando(
            connection,
            "PKG_DATOS.SP_LISTAR_PAGINADO");

        command.Parameters.Add(
            "p_pagina",
            OracleDbType.Int32).Value = pagina;

        var totalParameter = command.Parameters.Add(
            "p_total_registros",
            OracleDbType.Decimal);

        totalParameter.Direction = ParameterDirection.Output;

        command.Parameters.Add(
            "p_cursor",
            OracleDbType.RefCursor).Direction =
                ParameterDirection.Output;

        var datos = new List<Dato>();

        using (var reader = await command.ExecuteReaderAsync(
            cancellationToken))
        {
            while (await reader.ReadAsync(cancellationToken))
            {
                datos.Add(MapearDato(reader, true));
            }
        }

        long totalRegistros = LeerNumeroOracle(
            totalParameter.Value);

        return (datos, totalRegistros);
    }

    // OBTENER REGISTRO POR ID
    public async Task<Dato?> ObtenerAsync(
        long id,
        CancellationToken cancellationToken)
    {
        using var connection = _connectionFactory.CreateConnection();

        await connection.OpenAsync(cancellationToken);

        using var command = CrearComando(
            connection,
            "PKG_DATOS.SP_OBTENER");

        command.Parameters.Add(
            "p_id",
            OracleDbType.Int64).Value = id;

        command.Parameters.Add(
            "p_cursor",
            OracleDbType.RefCursor).Direction =
                ParameterDirection.Output;

        using var reader = await command.ExecuteReaderAsync(
            cancellationToken);

        if (!await reader.ReadAsync(cancellationToken))
        {
            return null;
        }

        return MapearDato(reader, false);
    }

    // CREAR REGISTRO
    public async Task<long> CrearAsync(
        Dato dato,
        CancellationToken cancellationToken)
    {
        using var connection = _connectionFactory.CreateConnection();

        await connection.OpenAsync(cancellationToken);

        using var transaction = connection.BeginTransaction();

        using var command = CrearComando(
            connection,
            "PKG_DATOS.SP_INSERTAR");

        command.Transaction = transaction;

        command.Parameters.Add(
            "p_codigo",
            OracleDbType.Varchar2).Value = dato.Codigo;

        command.Parameters.Add(
            "p_secuencia",
            OracleDbType.Int64).Value = dato.Secuencia;

        command.Parameters.Add(
            "p_fecha_recepcion",
            OracleDbType.TimeStamp).Value = dato.FechaRecepcion;

        command.Parameters.Add(
            "p_peso",
            OracleDbType.Decimal).Value = dato.Peso;

        command.Parameters.Add(
            "p_descripcion",
            OracleDbType.Varchar2).Value =
                (object?)dato.Descripcion ?? DBNull.Value;

        var idParameter = command.Parameters.Add(
            "p_id",
            OracleDbType.Decimal);

        idParameter.Direction = ParameterDirection.Output;

        await command.ExecuteNonQueryAsync(cancellationToken);

        long id = LeerNumeroOracle(idParameter.Value);

        await transaction.CommitAsync(cancellationToken);

        return id;
    }

    // ACTUALIZAR EXCLUSIVAMENTE LA DESCRIPCION
    public async Task ActualizarDescripcionAsync(
        long id,
        string? descripcion,
        CancellationToken cancellationToken)
    {
        using var connection = _connectionFactory.CreateConnection();

        await connection.OpenAsync(cancellationToken);

        using var transaction = connection.BeginTransaction();

        using var command = CrearComando(
            connection,
            "PKG_DATOS.SP_ACTUALIZAR_DESCRIPCION");

        command.Transaction = transaction;

        command.Parameters.Add(
            "p_id",
            OracleDbType.Int64).Value = id;

        command.Parameters.Add(
            "p_descripcion",
            OracleDbType.Varchar2).Value =
                (object?)descripcion ?? DBNull.Value;

        await command.ExecuteNonQueryAsync(cancellationToken);

        await transaction.CommitAsync(cancellationToken);
    }

    // ELIMINAR REGISTRO
    public async Task EliminarAsync(
        long id,
        CancellationToken cancellationToken)
    {
        using var connection = _connectionFactory.CreateConnection();

        await connection.OpenAsync(cancellationToken);

        using var transaction = connection.BeginTransaction();

        using var command = CrearComando(
            connection,
            "PKG_DATOS.SP_ELIMINAR");

        command.Transaction = transaction;

        command.Parameters.Add(
            "p_id",
            OracleDbType.Int64).Value = id;

        await command.ExecuteNonQueryAsync(cancellationToken);

        await transaction.CommitAsync(cancellationToken);
    }

    // CONFIGURACION COMUN DE PROCEDIMIENTOS ALMACENADOS
    private static OracleCommand CrearComando(
        OracleConnection connection,
        string procedimiento)
    {
        var command = connection.CreateCommand();

        command.CommandText = procedimiento;
        command.CommandType = CommandType.StoredProcedure;
        command.BindByName = true;
        command.CommandTimeout = 30;

        return command;
    }

    // CONVERSION DE REGISTROS ORACLE A OBJETOS C#
    private static Dato MapearDato(
        DbDataReader reader,
        bool incluirTotalCodigo)
    {
        return new Dato
        {
            Id = reader.GetInt64(
                reader.GetOrdinal("ID")),

            Codigo = reader.GetString(
                reader.GetOrdinal("CODIGO")),

            Secuencia = reader.GetInt64(
                reader.GetOrdinal("SECUENCIA")),

            FechaRecepcion = reader.GetDateTime(
                reader.GetOrdinal("FECHARECEPCION")),

            Peso = reader.GetDecimal(
                reader.GetOrdinal("PESO")),

            Descripcion = reader.IsDBNull(
                reader.GetOrdinal("DESCRIPCION"))
                    ? null
                    : reader.GetString(
                        reader.GetOrdinal("DESCRIPCION")),

            TotalCodigo = incluirTotalCodigo
                ? reader.GetInt64(
                    reader.GetOrdinal("TOTAL_CODIGO"))
                : null
        };
    }

    // CONVERSION DE PARAMETROS NUMERICOS DE ORACLE
    private static long LeerNumeroOracle(object valor)
    {
        if (valor is OracleDecimal numeroOracle)
        {
            return numeroOracle.ToInt64();
        }

        return Convert.ToInt64(valor);
    }
}