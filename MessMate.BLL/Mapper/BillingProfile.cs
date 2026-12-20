using AutoMapper;
using MessMate.BLL.DTOs.Billing;
using MessMate.DAL.Model;

namespace MessMate.BLL.Mapper
{
    public class BillingProfile : Profile
    {
        public BillingProfile()
        {
            CreateMap<FixedUtilityBill, UtilityBillDto>();

            CreateMap<CreateUtilityBillDto, FixedUtilityBill>()
                .ForMember(d => d.Id, o => o.Ignore())
                .ForMember(d => d.MessId, o => o.Ignore())
                .ForMember(d => d.AddedByUserId, o => o.Ignore())
                .ForMember(d => d.CreatedAt, o => o.Ignore())
                .ForMember(d => d.Note,
                    o => o.MapFrom(s => s.Note ?? string.Empty));

            CreateMap<UpdateUtilityBillDto, FixedUtilityBill>()
                .ForMember(d => d.Id, o => o.Ignore())
                .ForMember(d => d.MessId, o => o.Ignore())
                .ForMember(d => d.Month, o => o.Ignore())
                .ForMember(d => d.AddedByUserId, o => o.Ignore())
                .ForMember(d => d.CreatedAt, o => o.Ignore())
                .ForMember(d => d.Note,
                    o => o.MapFrom(s => s.Note ?? string.Empty));

            CreateMap<MonthlyStatement, MonthlyStatementDto>()
                .ForMember(d => d.MemberName, o => o.Ignore())
                .ForMember(d => d.BalanceStatus,
                    o => o.MapFrom(s => s.FinalBalance > 0
                        ? "Refundable"
                        : s.FinalBalance < 0
                            ? "Payable"
                            : "Settled"));
        }
    }
}