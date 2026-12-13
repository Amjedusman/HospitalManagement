using HospitalManagement.Application.Abstractions.Persistence.Repositories;
using HospitalManagement.Domain.Notifications.Aggregates;
using HospitalManagement.Infrastructure.Persistence.Context;

namespace HospitalManagement.Infrastructure.Repositories.Notifications;

internal sealed class NotificationRepository(HospitalManagementDbContext dbContext) : INotificationRepository
{
    public void Add(Notification notification) => dbContext.Notifications.Add(notification);
}
