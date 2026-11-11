using RideVasil.Domain.Models;
using RideVasil.Repositories.Interfaces;
using RideVasil.Services.DTOs.Messages;
using RideVasil.Services.Exceptions;
using RideVasil.Services.Helpers;
using RideVasil.Services.Interfaces;

public class RideMessageService : IRideMessageService
{
    // the current time from the injected clock (TimeProvider.System in the app, a fake clock in tests)
    private readonly TimeProvider _time;
    private DateTime UtcNow => _time.GetUtcNow().UtcDateTime;

    private readonly IRideRepository _rideRepository;
    private readonly IRideRequestRepository _rideRequestRepository;
    private readonly IRideMessageRepository _messageRepository;
    private readonly IUserRepository _userRepository;
    private readonly IRealtimeNotifier _realtimeNotifier;

    public RideMessageService(
        IRideRepository rideRepository,
        IRideRequestRepository rideRequestRepository,
        IRideMessageRepository messageRepository,
        IUserRepository userRepository,
        IRealtimeNotifier realtimeNotifier,
        TimeProvider time)
    {
        _time = time;
        _userRepository = userRepository;
        _realtimeNotifier = realtimeNotifier;
        _rideRepository = rideRepository;
        _rideRequestRepository = rideRequestRepository;
        _messageRepository = messageRepository;
    }

    public async Task<List<UnreadChatResponse>> GetUnreadCounts(Guid userId)
    {
        var counts = await _messageRepository.GetUnreadCountsAsync(userId);

        return counts.Select(c => new UnreadChatResponse
        {
            RideId = c.RideId,
            AsDriver = c.AsDriver,
            Count = c.Count
        }).ToList();
    }

    public async Task MarkRead(Guid rideId, Guid userId)
    {
        var ride = await _rideRepository.GetByIdAsync(rideId);

        if (ride == null)
            throw new NotFoundException("Ride not found");

        var passengerIds = await _rideRequestRepository.GetAcceptedPassengerIds(rideId);

        if (ride.DriverId != userId && !passengerIds.Contains(userId))
            throw new ForbiddenException("You are not part of this ride");

        await _messageRepository.MarkReadAsync(userId, rideId, UtcNow);
    }

    public async Task<List<MessageResponse>> GetMessages(Guid rideId, Guid userId)
    {
        var ride = await _rideRepository.GetByIdAsync(rideId);

        if (ride == null)
            throw new NotFoundException("Ride not found");

        var passengerIds = await _rideRequestRepository.GetAcceptedPassengerIds(rideId);

        bool isDriver = ride.DriverId == userId;
        bool isPassenger = passengerIds.Contains(userId);

        if (!isDriver && !isPassenger)
            throw new ForbiddenException("You are not part of this ride");

        var messages = await _messageRepository.GetRideMessagesAsync(rideId);

        return messages.Select(m => new MessageResponse
        {
            Id = m.Id,
            RideId = m.RideId,
            SenderId = m.SenderId,
            SenderName = m.Sender.Name,
            SenderProfilePictureUrl = m.Sender.ProfilePictureUrl,
            Text = m.Text,
            CreatedAt = m.CreatedAt
        }).ToList();
    }

    public async Task<MessageResponse> SendMessage(Guid rideId, Guid userId, string text)
    {
        text = InputRules.RequiredText(text, InputRules.MessageMax, "Message");

        var ride = await _rideRepository.GetByIdAsync(rideId);

        if (ride == null)
            throw new NotFoundException("Ride not found");

        var passengerIds = await _rideRequestRepository.GetAcceptedPassengerIds(rideId);

        bool isDriver = ride.DriverId == userId;
        bool isPassenger = passengerIds.Contains(userId);

        if (!isDriver && !isPassenger)
            throw new ForbiddenException("You are not part of this ride");

        var message = new RideMessage
        {
            Id = Guid.NewGuid(),
            RideId = rideId,
            SenderId = userId,
            Text = text,
            CreatedAt = UtcNow
        };

        await _messageRepository.AddAsync(message);

        var sender = await _userRepository.GetByIdAsync(userId);

        var response = new MessageResponse
        {
            Id = message.Id,
            RideId = rideId,
            SenderId = userId,
            SenderName = sender?.Name ?? "",
            SenderProfilePictureUrl = sender?.ProfilePictureUrl,
            Text = message.Text,
            CreatedAt = message.CreatedAt
        };

        // push it live to everyone on the ride (driver + accepted passengers, sender included);
        // if this fails the message is still saved and clients pick it up by polling
        try
        {
            await _realtimeNotifier.MessageCreatedAsync(passengerIds.Append(ride.DriverId), response);
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"Live message push failed: {ex.Message}");
        }

        return response;
    }
}