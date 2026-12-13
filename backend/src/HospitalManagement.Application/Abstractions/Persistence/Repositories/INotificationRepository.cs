using HospitalManagement.Domain.Notifications.Aggregates;

namespace HospitalManagement.Application.Abstractions.Persistence.Repositories;

public interface INotificationRepository
{
    void Add(Notification notification);
}
