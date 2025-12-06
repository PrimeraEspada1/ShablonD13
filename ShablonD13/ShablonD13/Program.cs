using System;

public interface ITicketMachineState
{
    void SelectTicket(TicketMachine context, TicketType type);
    void InsertMoney(TicketMachine context, decimal amount);
    void Cancel(TicketMachine context);
    void DispenseTicket(TicketMachine context);
}

public class TicketMachine
{
    public ITicketMachineState CurrentState { get; set; }
    public decimal InsertedMoney { get; set; } = 0;
    public TicketType? SelectedTicket { get; private set; } = null;
    public bool HasTickets => TicketsLeft > 0;
    public int TicketsLeft { get; private set; } = 10;

    public TicketMachine()
    {
        CurrentState = new IdleState();
    }

    public void SetSelectedTicket(TicketType type) => SelectedTicket = type;
    public void ClearSelectedTicket() => SelectedTicket = null;

    public void SelectTicket(TicketType type) => CurrentState.SelectTicket(this, type);
    public void InsertMoney(decimal amount) => CurrentState.InsertMoney(this, amount);
    public void Cancel() => CurrentState.Cancel(this);
    public void DispenseTicket() => CurrentState.DispenseTicket(this);

    public void SetState(ITicketMachineState state) => CurrentState = state;

    public void Reset()
    {
        InsertedMoney = 0;
        ClearSelectedTicket();
    }

    public void DecreaseTicketCount() => TicketsLeft--;
}

public enum TicketType
{
    Single,
    Daily,
    Monthly
}

public static class TicketPrices
{
    public static decimal GetPrice(TicketType type) => type switch
    {
        TicketType.Single => 50m,
        TicketType.Daily => 150m,
        TicketType.Monthly => 1200m,
        _ => throw new ArgumentException("Неизвестный тип билета")
    };
}

public class IdleState : ITicketMachineState
{
    public void SelectTicket(TicketMachine context, TicketType type)
    {
        if (!context.HasTickets)
        {
            Console.WriteLine("Билеты закончились!");
            return;
        }

        context.SetSelectedTicket(type);
        decimal price = TicketPrices.GetPrice(type);
        Console.WriteLine($"Выбран билет: {type} — цена: {price} руб.");
        context.SetState(new WaitingForMoneyState());
    }

    public void InsertMoney(TicketMachine context, decimal amount) =>
        Console.WriteLine("Сначала выберите билет.");

    public void Cancel(TicketMachine context) =>
        Console.WriteLine("Нечего отменять.");

    public void DispenseTicket(TicketMachine context) =>
        Console.WriteLine("Сначала выберите билет.");
}

public class WaitingForMoneyState : ITicketMachineState
{
    public void SelectTicket(TicketMachine context, TicketType type) =>
        Console.WriteLine("Уже выбран билет. Внесите деньги или отмените.");

    public void InsertMoney(TicketMachine context, decimal amount)
    {
        if (amount <= 0)
        {
            Console.WriteLine("Сумма должна быть положительной.");
            return;
        }

        context.InsertedMoney += amount;
        decimal price = TicketPrices.GetPrice(context.SelectedTicket!.Value);
        Console.WriteLine($"Внесено: {amount} руб. Всего: {context.InsertedMoney} руб. Нужно: {price} руб.");

        if (context.InsertedMoney >= price)
        {
            context.SetState(new MoneyReceivedState());
        }
    }

    public void Cancel(TicketMachine context)
    {
        if (context.InsertedMoney > 0)
            Console.WriteLine($"Покупка отменена. Возвращено: {context.InsertedMoney} руб.");
        else
            Console.WriteLine("Покупка отменена.");

        context.Reset();
        context.SetState(new TransactionCanceledState());
    }

    public void DispenseTicket(TicketMachine context) =>
        Console.WriteLine("Недостаточно денег.");
}

public class MoneyReceivedState : ITicketMachineState
{
    public void SelectTicket(TicketMachine context, TicketType type) =>
        Console.WriteLine("Билет уже выбран и оплачен.");

    public void InsertMoney(TicketMachine context, decimal amount)
    {
        context.InsertedMoney += amount;
        Console.WriteLine($"Дополнительно внесено: {amount} руб. (будет сдача)");
    }

    public void Cancel(TicketMachine context)
    {
        Console.WriteLine($"Покупка отменена. Возвращено: {context.InsertedMoney} руб.");
        context.Reset();
        context.SetState(new TransactionCanceledState());
    }

    public void DispenseTicket(TicketMachine context)
    {
        decimal price = TicketPrices.GetPrice(context.SelectedTicket!.Value);
        decimal change = context.InsertedMoney - price;

        if (change > 0)
        {
            Console.WriteLine($"Выдача сдачи: {change} руб.");
        }

        Console.WriteLine($"Билет выдан: {context.SelectedTicket}");
        context.DecreaseTicketCount();
        context.Reset();
        context.SetState(new TicketDispensedState());
    }
}

public class TicketDispensedState : ITicketMachineState
{
    public void SelectTicket(TicketMachine context, TicketType type)
    {
        context.SetState(new IdleState());
        context.SelectTicket(type);
    }

    public void InsertMoney(TicketMachine context, decimal amount) =>
        Console.WriteLine("Билет уже выдан. Деньги не принимаются.");

    public void Cancel(TicketMachine context) =>
        Console.WriteLine("Нельзя отменить завершённую покупку.");

    public void DispenseTicket(TicketMachine context) =>
        Console.WriteLine("Билет уже выдан.");
}

public class TransactionCanceledState : ITicketMachineState
{
    public void SelectTicket(TicketMachine context, TicketType type)
    {
        context.SetState(new IdleState());
        context.SelectTicket(type);
    }

    public void InsertMoney(TicketMachine context, decimal amount) =>
        Console.WriteLine("Сначала выберите билет.");

    public void Cancel(TicketMachine context) =>
        Console.WriteLine("Транзакция уже отменена.");

    public void DispenseTicket(TicketMachine context) =>
        Console.WriteLine("Покупка была отменена.");
}

class Program
{
    static void Main()
    {
        var machine = new TicketMachine();

        Console.WriteLine("=== Автомат по продаже билетов ===\n");

        machine.SelectTicket(TicketType.Daily);
        machine.InsertMoney(100);
        machine.InsertMoney(60);
        machine.DispenseTicket();

        Console.WriteLine("\n--- Новая покупка ---\n");

        machine.SelectTicket(TicketType.Single);
        machine.InsertMoney(30);
        machine.Cancel();

        Console.WriteLine("\n--- Покупка без сдачи ---\n");

        machine.SelectTicket(TicketType.Single);
        machine.InsertMoney(50);
        machine.DispenseTicket();

        Console.WriteLine($"\nОсталось билетов: {machine.TicketsLeft}");
    }
}