using AutoMapper;
using Brandintelle.Application.DTOs.Monitoring;
using Brandintelle.Persistence.Entities;

namespace Brandintelle.Infrastructure.MappingProfiles;

public class MonitoringMappingProfile : Profile
{
    public MonitoringMappingProfile()
    {
        // ApiCallLogDto <-> ApiCallLog mapping
        CreateMap<ApiCallLogDto, ApiCallLog>()
            .ForMember(dest => dest.Id, opt => opt.Ignore()) // Auto-generated
            .ForMember(dest => dest.CreatedAt, opt => opt.Ignore()) // Set by base entity
            .ForMember(dest => dest.UpdatedAt, opt => opt.Ignore()) // Set by base entity
            .ForMember(dest => dest.CreatedBy, opt => opt.Ignore()) // Set by base entity
            .ForMember(dest => dest.UpdatedBy, opt => opt.Ignore()) // Set by base entity
            .ForMember(dest => dest.IsActive, opt => opt.MapFrom(src => true)); // Default to active

        CreateMap<ApiCallLog, ApiCallLogDto>();
    }
}
