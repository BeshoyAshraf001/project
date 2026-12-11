using DAL.Entities;
using DAL.Enums.Consultations;
using DAL.Enums.Payments;

namespace BLL.Services.MobileAdvisor.ConsultationService;

public static class ConsultationChatAccess
{
    public static bool CanRead(Consultation consultation)
    {
        if (consultation.Status is not (ConsultationStatus.InProgress
            or ConsultationStatus.AwaitingCustomerCompletion
            or ConsultationStatus.Completed))
            return false;

        return consultation.AgreedPrice <= 0
            || consultation.Payments.Any(payment => payment.Status == PaymentStatus.Succeeded);
    }

    public static bool CanSend(Consultation consultation) =>
        (consultation.Status is ConsultationStatus.InProgress or ConsultationStatus.AwaitingCustomerCompletion)
        && CanRead(consultation);
}
