using RideVasil.Domain.Models;
using RideVasil.Repositories.Interfaces;
using RideVasil.Services.DTOs.Messages;
using RideVasil.Services.Exceptions;

public class RideMessageService : IRideMessageService
{
    private readonly IRideRepository _rideRepository;
    private readonly IRideRequestRepository _rideRequestRepository;
    private readonly IRideMessageRepository _messageRepository;

    public RideMessageService(
        IRideRepository rideRepository,
        IRideRequestRepository rideRequestRepository,
        IRideMessageRepository messageRepository)
    {
        _rideRepository = rideRepository;
        _rideRequestRepository = rideRequestRepository;
        _messageRepository = messageRepository;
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
            SenderId = m.SenderId,
            SenderName = m.Sender.Name,
            SenderProfilePictureUrl = m.Sender.ProfilePictureUrl,
            Text = m.Text,
            CreatedAt = m.CreatedAt
        }).ToList();
    }

    public async Task SendMessage(Guid rideId, Guid userId, string text)
    {
        if (string.IsNullOrWhiteSpace(text))
            throw new BadRequestException("Message cannot be empty");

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
            CreatedAt = DateTime.UtcNow
        };

        await _messageRepository.AddAsync(message);
    }
}