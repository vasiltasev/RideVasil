using Microsoft.EntityFrameworkCore;
using RideVasil.Domain.Models;
using RideVasil.Repositories.Interfaces;
using RideVasil.Services.DTOs.Users;
using RideVasil.Services.Exceptions;
using RideVasil.Services.Helpers;
using RideVasil.Services.Interfaces;

namespace RideVasil.Services.Implementations
{
    public class SavedCarService : ISavedCarService
    {
        // the current time from the injected clock (TimeProvider.System in the app, a fake clock in tests)
        private readonly TimeProvider _time;
        private DateTime UtcNow => _time.GetUtcNow().UtcDateTime;

        public const int MaxCarsPerUser = 5;

        private readonly ISavedCarRepository _carRepository;

        public SavedCarService(ISavedCarRepository carRepository,
            TimeProvider time)
        {
            _time = time;
            _carRepository = carRepository;
        }

        public async Task<List<SavedCarResponse>> GetMineAsync(Guid userId)
        {
            return (await _carRepository.GetForUserAsync(userId)).Select(ToResponse).ToList();
        }

        public async Task<SavedCarResponse> CreateAsync(Guid userId, SavedCarRequest request)
        {
            var car = new SavedCar { Id = Guid.NewGuid(), UserId = userId, CreatedAt = UtcNow };
            Apply(car, request);

            var existing = await _carRepository.GetForUserAsync(userId);

            if (existing.Count >= MaxCarsPerUser)
                throw new BadRequestException($"You can save at most {MaxCarsPerUser} cars");

            if (existing.Any(c => c.LicensePlate == car.LicensePlate))
                throw new BadRequestException("You already saved a car with this license plate");

            // the first car is the default automatically
            var makeDefault = request.IsDefault || existing.Count == 0;

            try
            {
                await _carRepository.AddAsync(car);
            }
            catch (DbUpdateException)
            {
                throw new BadRequestException("This car could not be saved. Please try again.");
            }

            if (makeDefault)
            {
                await _carRepository.SetDefaultAsync(car.Id, userId);
                car.IsDefault = true;
            }

            return ToResponse(car);
        }

        public async Task<SavedCarResponse> UpdateAsync(Guid userId, Guid carId, SavedCarRequest request)
        {
            var car = await _carRepository.GetAsync(carId, userId) ?? throw new NotFoundException("Car not found");
            var wasDefault = car.IsDefault;

            Apply(car, request);

            var others = (await _carRepository.GetForUserAsync(userId)).Where(c => c.Id != carId);
            if (others.Any(c => c.LicensePlate == car.LicensePlate))
                throw new BadRequestException("You already saved a car with this license plate");

            car.IsDefault = wasDefault;
            await _carRepository.UpdateAsync(car);

            if (request.IsDefault && !wasDefault)
            {
                await _carRepository.SetDefaultAsync(carId, userId);
                car.IsDefault = true;
            }

            return ToResponse(car);
        }

        public async Task DeleteAsync(Guid userId, Guid carId)
        {
            var car = await _carRepository.GetAsync(carId, userId) ?? throw new NotFoundException("Car not found");
            var wasDefault = car.IsDefault;

            await _carRepository.DeleteAsync(carId, userId);

            // keep a default as long as there are cars: the newest remaining one takes over
            if (wasDefault)
            {
                var next = (await _carRepository.GetForUserAsync(userId)).FirstOrDefault();
                if (next != null)
                    await _carRepository.SetDefaultAsync(next.Id, userId);
            }
        }

        public async Task SetDefaultAsync(Guid userId, Guid carId)
        {
            _ = await _carRepository.GetAsync(carId, userId) ?? throw new NotFoundException("Car not found");
            await _carRepository.SetDefaultAsync(carId, userId);
        }

        // same rules as the car on a ride
        private static void Apply(SavedCar car, SavedCarRequest request)
        {
            car.Make = InputRules.CarText(request.Make, "Car make");
            car.Model = InputRules.CarText(request.Model, "Car model");
            car.Year = InputRules.CarYear(request.Year);
            car.Color = InputRules.CarText(request.Color, "Car color", InputRules.CarColorMax);
            car.LicensePlate = InputRules.LicensePlate(request.LicensePlate);
        }

        private static SavedCarResponse ToResponse(SavedCar c) => new()
        {
            Id = c.Id,
            Make = c.Make,
            Model = c.Model,
            Year = c.Year,
            Color = c.Color,
            LicensePlate = c.LicensePlate,
            IsDefault = c.IsDefault
        };
    }
}
