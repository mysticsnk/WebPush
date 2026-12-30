using System.Net;
using System.Text.Json;
using Lib.Net.Http.WebPush;
using Microsoft.EntityFrameworkCore;
using WebPush.Models;

namespace WebPush.Services;

// Надсилає одну нотифікацію на всі пристрої її власника
public class WebPushSender(AppDbContext db, PushServiceClient client, ILogger<WebPushSender> logger)
{
    public async Task SendAsync(Notification notification, CancellationToken cancellationToken)
    {
        var subscriptions = await db.PushSubscriptions
            .Where(s => s.UserId == notification.UserId)
            .ToListAsync(cancellationToken);

        // Те, що отримає service worker у event.data
        var payload = JsonSerializer.Serialize(new
        {
            id = notification.Id,
            title = notification.Type,
            body = notification.Message,
            url = notification.ActionUrl ?? "/"
        }, JsonSerializerOptions.Web);

        var message = new PushMessage(payload)
        {
            TimeToLive = 24 * 60 * 60, // скільки секунд тримати для офлайн-браузера
            Urgency = PushMessageUrgency.Normal
        };

        foreach (var stored in subscriptions)
        {
            var subscription = new PushSubscription { Endpoint = stored.Endpoint };
            subscription.SetKey(PushEncryptionKeyName.P256DH, stored.P256DH);
            subscription.SetKey(PushEncryptionKeyName.Auth, stored.Auth);

            try
            {
                await client.RequestPushMessageDeliveryAsync(subscription, message, cancellationToken);
                logger.LogInformation("Push {Id} прийнято для підписки {Subscription}", notification.Id, stored.Id);
            }
            catch (PushServiceClientException ex)
                when (ex.StatusCode is HttpStatusCode.Gone or HttpStatusCode.NotFound)
            {
                // Підписки більше не існує
                db.PushSubscriptions.Remove(stored);
                logger.LogInformation("Підписку {Subscription} видалено: {Status}", stored.Id, (int)ex.StatusCode);
            }
            catch (PushServiceClientException ex)
            {
                logger.LogWarning("Підписка {Subscription}: push service відповів {Status}",
                    stored.Id, (int)ex.StatusCode);
            }
        }
    }

    // Трохи дивно сказано у завданні 4, бо якщо робити метод з довільним payload у ньому
    // не можна зробити reminderId і body = Text, так як це специфічно для Reminders.
    // виходить треба робити два метода, один для Reminders і 1 загальний по приколу
    public async Task SendAsync<T>(int userId, T payload, CancellationToken stoppingToken)
    {
        var subscriptions = await db.PushSubscriptions
            .Where(s => s.UserId == userId)
            .ToListAsync(stoppingToken);

        if (payload == null) return;

        // Те, що отримає service worker у event.data
        var serializedPayload = JsonSerializer.Serialize(payload);

        var message = new PushMessage(serializedPayload)
        {
            TimeToLive = 600,
            Urgency = PushMessageUrgency.High
        };

        foreach (var stored in subscriptions)
        {
            var subscription = new PushSubscription { Endpoint = stored.Endpoint };
            subscription.SetKey(PushEncryptionKeyName.P256DH, stored.P256DH);
            subscription.SetKey(PushEncryptionKeyName.Auth, stored.Auth);

            try
            {
                await client.RequestPushMessageDeliveryAsync(subscription, message, stoppingToken);
                logger.LogInformation("Push прийнято для підписки {Subscription}", stored.Id);
            }
            catch (PushServiceClientException ex)
                when (ex.StatusCode is HttpStatusCode.Gone or HttpStatusCode.NotFound)
            {
                // Підписки більше не існує
                db.PushSubscriptions.Remove(stored);
                logger.LogInformation("Підписку {Subscription} видалено: {Status}", stored.Id, (int)ex.StatusCode);
            }
            catch (PushServiceClientException ex)
            {
                logger.LogWarning("Підписка {Subscription}: push service відповів {Status}",
                    stored.Id, (int)ex.StatusCode);
            }
        }
    }
    
    public async Task SendAsync(Reminder reminder, CancellationToken cancellationToken)
    {
        var subscriptions = await db.PushSubscriptions
            .Where(s => s.UserId == reminder.UserId)
            .ToListAsync(cancellationToken);

        // Те, що отримає service worker у event.data
        var payload = JsonSerializer.Serialize(new
        {
            reminderId = reminder.Id,
            body = reminder.Text,
        }, JsonSerializerOptions.Web);

        var message = new PushMessage(payload)
        {
            TimeToLive = 600, // скільки секунд тримати для офлайн-браузера
            Urgency = PushMessageUrgency.High
        };

        foreach (var stored in subscriptions)
        {
            var subscription = new PushSubscription { Endpoint = stored.Endpoint };
            subscription.SetKey(PushEncryptionKeyName.P256DH, stored.P256DH);
            subscription.SetKey(PushEncryptionKeyName.Auth, stored.Auth);

            try
            {
                await client.RequestPushMessageDeliveryAsync(subscription, message, cancellationToken);
                logger.LogInformation("Push {Id} прийнято для підписки {Subscription}", reminder.Id, stored.Id);
            }
            catch (PushServiceClientException ex)
                when (ex.StatusCode is HttpStatusCode.Gone or HttpStatusCode.NotFound)
            {
                // Підписки більше не існує
                db.PushSubscriptions.Remove(stored);
                logger.LogInformation("Підписку {Subscription} видалено: {Status}", stored.Id, (int)ex.StatusCode);
            }
            catch (PushServiceClientException ex)
            {
                logger.LogWarning("Підписка {Subscription}: push service відповів {Status}",
                    stored.Id, (int)ex.StatusCode);
            }
        }
    }
}