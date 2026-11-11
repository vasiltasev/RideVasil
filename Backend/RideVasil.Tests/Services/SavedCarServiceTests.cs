using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Time.Testing;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using RideVasil.Domain.Models;
using RideVasil.Repositories.Interfaces;
using RideVasil.Services.DTOs.Users;
using RideVasil.Services.Exceptions;
using RideVasil.Services.Implementations;

namespace RideVasil.Tests.Services
{
    // Unit tests for SavedCarService: Profile -> My cars (at most 5, one default).
    public class SavedCarServiceTests
    {
        private readonly FakeTimeProvider _clock = new(new DateTimeOffset(2026, 11, 11, 12, 0, 0, TimeSpan.Zero));
        private readonly ISavedCarRepository _cars = Substitute.For<ISavedCarRepository>();
        private readonly SavedCarService _service;

        private readonly Guid _me = Guid.NewGuid();

        public SavedCarServiceTests()
        {
            _service = new SavedCarService(_cars, _clock);
        }

        private static SavedCarRequest Golf(string plate = "sk 1234 ab", bool isDefault = false) => new()
        {
            Make = " Volkswagen ", Model = "Golf", Year = 2019, Color = "Gray", LicensePlate = plate, IsDefault = isDefault
        };

        private SavedCar Stored(string plate, bool isDefault = false)
        {
            var car = new SavedCar { Id = Guid.NewGuid(), UserId = _me, Make = "Skoda", Model = "Octavia", Year = 2018, Color = "Blue", LicensePlate = plate, IsDefault = isDefault };
            _cars.GetAsync(car.Id, _me).Returns(car);
            return car;
        }

        private void MyCars(params SavedCar[] cars) => _cars.GetForUserAsync(_me).Returns(cars.ToList());

        // ------------------------------------------------------------------ create

        [Fact]
        public async Task The_first_car_becomes_the_default_automatically()
        {
            MyCars();

            var response = await _service.CreateAsync(_me, Golf());

            Assert.True(response.IsDefault);
            Assert.Equal("SK 1234 AB", response.LicensePlate);    // cleaned like on a ride
            Assert.Equal("Volkswagen", response.Make);
            await _cars.Received(1).AddAsync(Arg.Is<SavedCar>(c => c.UserId == _me && c.CreatedAt == _clock.GetUtcNow().UtcDateTime));
            await _cars.Received(1).SetDefaultAsync(response.Id, _me);
        }

        [Fact]
        public async Task A_second_car_is_not_the_default_unless_asked()
        {
            MyCars(Stored("SK 1111 AA", isDefault: true));

            var response = await _service.CreateAsync(_me, Golf());

            Assert.False(response.IsDefault);
            await _cars.DidNotReceive().SetDefaultAsync(Arg.Any<Guid>(), Arg.Any<Guid>());
        }

        [Fact]
        public async Task A_second_car_can_be_made_the_default()
        {
            MyCars(Stored("SK 1111 AA", isDefault: true));

            var response = await _service.CreateAsync(_me, Golf(isDefault: true));

            Assert.True(response.IsDefault);
            await _cars.Received(1).SetDefaultAsync(response.Id, _me);
        }

        [Fact]
        public async Task You_can_save_at_most_5_cars()
        {
            MyCars(Stored("SK 1111 AA"), Stored("SK 2222 AA"), Stored("SK 3333 AA"), Stored("SK 4444 AA"), Stored("SK 5555 AA"));

            var ex = await Assert.ThrowsAsync<BadRequestException>(() => _service.CreateAsync(_me, Golf()));

            Assert.Equal("You can save at most 5 cars", ex.Message);
            await _cars.DidNotReceive().AddAsync(Arg.Any<SavedCar>());
        }

        [Fact]
        public async Task The_same_license_plate_cant_be_saved_twice()
        {
            MyCars(Stored("SK 1234 AB"));

            // typed in lowercase, but it is the same plate after cleaning
            var ex = await Assert.ThrowsAsync<BadRequestException>(() => _service.CreateAsync(_me, Golf("sk 1234 ab")));

            Assert.Equal("You already saved a car with this license plate", ex.Message);
        }

        [Fact]
        public async Task Car_details_follow_the_ride_rules()
        {
            MyCars();

            var ex = await Assert.ThrowsAsync<BadRequestException>(() => _service.CreateAsync(_me, Golf(plate: "")));

            Assert.Equal("License plate is required", ex.Message);
        }

        [Fact]
        public async Task A_database_error_gives_a_friendly_message()
        {
            MyCars();
            _cars.AddAsync(Arg.Any<SavedCar>()).ThrowsAsync(new DbUpdateException("unique index"));

            var ex = await Assert.ThrowsAsync<BadRequestException>(() => _service.CreateAsync(_me, Golf()));

            Assert.Equal("This car could not be saved. Please try again.", ex.Message);
        }

        // ------------------------------------------------------------------ update

        [Fact]
        public async Task Editing_a_car_keeps_its_default_flag()
        {
            var car = Stored("SK 1111 AA", isDefault: true);
            MyCars(car);

            var response = await _service.UpdateAsync(_me, car.Id, Golf("SK 1111 AA"));

            Assert.True(response.IsDefault);       // the request said IsDefault = false, but editing never removes it
            Assert.Equal("Golf", car.Model);
            await _cars.Received(1).UpdateAsync(car);
            await _cars.DidNotReceive().SetDefaultAsync(Arg.Any<Guid>(), Arg.Any<Guid>());
        }

        [Fact]
        public async Task Editing_can_make_a_car_the_default()
        {
            var car = Stored("SK 1111 AA");
            MyCars(car);

            var response = await _service.UpdateAsync(_me, car.Id, Golf("SK 1111 AA", isDefault: true));

            Assert.True(response.IsDefault);
            await _cars.Received(1).SetDefaultAsync(car.Id, _me);
        }

        [Fact]
        public async Task Editing_cant_copy_another_cars_plate()
        {
            var car = Stored("SK 1111 AA");
            MyCars(car, Stored("SK 1234 AB"));

            var ex = await Assert.ThrowsAsync<BadRequestException>(() => _service.UpdateAsync(_me, car.Id, Golf("SK 1234 AB")));

            Assert.Equal("You already saved a car with this license plate", ex.Message);
            await _cars.DidNotReceive().UpdateAsync(Arg.Any<SavedCar>());
        }

        // ------------------------------------------------------------------ delete and default

        [Fact]
        public async Task Deleting_the_default_car_makes_the_next_one_default()
        {
            var car = Stored("SK 1111 AA", isDefault: true);
            var next = Stored("SK 2222 AA");
            MyCars(next);   // what is left after the delete

            await _service.DeleteAsync(_me, car.Id);

            await _cars.Received(1).DeleteAsync(car.Id, _me);
            await _cars.Received(1).SetDefaultAsync(next.Id, _me);
        }

        [Fact]
        public async Task Deleting_the_last_car_leaves_no_default()
        {
            var car = Stored("SK 1111 AA", isDefault: true);
            MyCars();

            await _service.DeleteAsync(_me, car.Id);

            await _cars.DidNotReceive().SetDefaultAsync(Arg.Any<Guid>(), Arg.Any<Guid>());
        }

        [Fact]
        public async Task Deleting_another_car_doesnt_touch_the_default()
        {
            var car = Stored("SK 1111 AA");

            await _service.DeleteAsync(_me, car.Id);

            await _cars.DidNotReceive().SetDefaultAsync(Arg.Any<Guid>(), Arg.Any<Guid>());
        }

        [Fact]
        public async Task Setting_the_default_saves_it()
        {
            var car = Stored("SK 1111 AA");

            await _service.SetDefaultAsync(_me, car.Id);

            await _cars.Received(1).SetDefaultAsync(car.Id, _me);
        }

        // someone else's car (or a deleted one) is simply "not found" for you
        [Fact]
        public async Task Unknown_cars_say_not_found()
        {
            var id = Guid.NewGuid();

            Assert.Equal("Car not found", (await Assert.ThrowsAsync<NotFoundException>(() => _service.UpdateAsync(_me, id, Golf()))).Message);
            Assert.Equal("Car not found", (await Assert.ThrowsAsync<NotFoundException>(() => _service.DeleteAsync(_me, id))).Message);
            Assert.Equal("Car not found", (await Assert.ThrowsAsync<NotFoundException>(() => _service.SetDefaultAsync(_me, id))).Message);
        }

        [Fact]
        public async Task My_cars_are_listed()
        {
            MyCars(Stored("SK 1111 AA", isDefault: true), Stored("SK 2222 AA"));

            var cars = await _service.GetMineAsync(_me);

            Assert.Equal(new[] { "SK 1111 AA", "SK 2222 AA" }, cars.Select(c => c.LicensePlate));
            Assert.True(cars[0].IsDefault);
        }
    }
}
