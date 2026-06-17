using Moq;
using SSF.Interop.SIIFNacion.Application.Common.Interfaces.ExternalServices.SIIF;
using SSF.Interop.SIIFNacion.Application.Contracts.Persistence;
using SSF.Interop.SIIFNacion.Application.DTOs.External.SIIF.Common;
using SSF.Interop.SIIFNacion.Application.DTOs.External.SIIF.Contracts;
using SSF.Interop.SIIFNacion.Application.DTOs.External.SIIF.Response.Contracts;
using SSF.Interop.SIIFNacion.Application.Features.SIIF.Requests.Queries;
using SSF.Interop.SIIFNacion.Domain.Cdp;
using System.Text.Json;

namespace SSF.Interop.SIIFNacion.Application.Tests.Features.SIIF;

public class ConsultarCdpQueryHandlerTests
{
    private readonly Mock<ISiifBudgetService> _siif = new();
    private readonly Mock<ICdpRepository> _cdpRepo = new();
    private readonly Mock<ICdpPaginadoRepository> _paginadoRepo = new();
    private readonly ConsultarCdpQueryHandler _sut;

    public ConsultarCdpQueryHandlerTests()
    {
        _sut = new ConsultarCdpQueryHandler(_siif.Object, _cdpRepo.Object, _paginadoRepo.Object);
    }

    [Fact]
    public async Task Handle_sinSolicitudesActivas_noInvocaSiif()
    {
        _paginadoRepo
            .Setup(r => r.EnumerateDistinctNnSolicitudCdpActivosAsync(It.IsAny<string?>(), It.IsAny<CancellationToken>()))
            .Returns(EmptySolicitudes());

        await _sut.Handle(BaseQuery(), CancellationToken.None);

        _siif.Verify(
            s => s.ConsultarCdpAsync(It.IsAny<ConsultarCdpRequestDto>(), It.IsAny<SiifRequestHeaderDto>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task Handle_dosSolicitudes_invocaSiifConCodSolCdpYAgregaPersistencia()
    {
        _paginadoRepo
            .Setup(r => r.EnumerateDistinctNnSolicitudCdpActivosAsync("PCI-1", It.IsAny<CancellationToken>()))
            .Returns(StreamSolicitudes(1012m, 2024m));

        _siif.Setup(s => s.ConsultarCdpAsync(
                It.IsAny<ConsultarCdpRequestDto>(),
                It.IsAny<SiifRequestHeaderDto>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((ConsultarCdpRequestDto body, SiifRequestHeaderDto _, CancellationToken _) =>
                new ConsultarCdpResponseDto { Data = BuildExpedicionJson(body.CodSolCDP!) });

        _cdpRepo.Setup(r => r.SaveCdpAsync(It.IsAny<CdpExpedido>(), It.IsAny<IEnumerable<CdpItem>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);

        var result = await _sut.Handle(BaseQuery(), CancellationToken.None);

        Assert.Equal(2, result.Persistencia.RegistrosInsertados);
        Assert.Equal(0, result.Persistencia.RegistrosOmitidos);

        _siif.Verify(
            s => s.ConsultarCdpAsync(
                It.Is<ConsultarCdpRequestDto>(b => b.CodSolCDP == "1012" && b.IdentificacionPCI == "PCI-1"),
                It.IsAny<SiifRequestHeaderDto>(),
                It.IsAny<CancellationToken>()),
            Times.Once);

        _siif.Verify(
            s => s.ConsultarCdpAsync(
                It.Is<ConsultarCdpRequestDto>(b => b.CodSolCDP == "2024"),
                It.IsAny<SiifRequestHeaderDto>(),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task Handle_respuestaSinExpedicion_cuentaOmitido()
    {
        _paginadoRepo
            .Setup(r => r.EnumerateDistinctNnSolicitudCdpActivosAsync(It.IsAny<string?>(), It.IsAny<CancellationToken>()))
            .Returns(StreamSolicitudes(99m));

        _siif.Setup(s => s.ConsultarCdpAsync(
                It.IsAny<ConsultarCdpRequestDto>(),
                It.IsAny<SiifRequestHeaderDto>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ConsultarCdpResponseDto { Data = JsonDocument.Parse("{\"State\":\"OK\"}").RootElement.Clone() });

        var result = await _sut.Handle(BaseQuery(), CancellationToken.None);

        Assert.Equal(1, result.Persistencia.RegistrosOmitidos);
        _cdpRepo.Verify(
            r => r.SaveCdpAsync(It.IsAny<CdpExpedido>(), It.IsAny<IEnumerable<CdpItem>>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    private static ConsultarCdpQuery BaseQuery() => new()
    {
        CodPciHeader = "PCI-H",
        LoginUsuarioSiifHeader = "user",
        ConsecutivoHeader = "1",
        IdentificacionPCI = "PCI-1"
    };

    private static async IAsyncEnumerable<decimal> EmptySolicitudes()
    {
        await Task.CompletedTask;
        yield break;
    }

    private static async IAsyncEnumerable<decimal> StreamSolicitudes(params decimal[] values)
    {
        foreach (var v in values)
            yield return v;
        await Task.CompletedTask;
    }

    private static JsonElement BuildExpedicionJson(string codSol)
    {
        var json = $$"""
        {
          "expedicionCDPSal": {
            "CodSolCDP": "{{codSol}}",
            "Consecutivo": "1",
            "Estado": "A",
            "TipoSolCDP": "T",
            "Descripcion": "D",
            "SaldoCertificadoNC": "0",
            "Valortotal": "100",
            "ItemsCDP": []
          }
        }
        """;
        return JsonDocument.Parse(json).RootElement.Clone();
    }
}
