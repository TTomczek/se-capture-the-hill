using System;
using CaptureTheHill.Content.Data.Scripts.Capture_the_Hill.logging;

namespace CaptureTheHillTest.Capture_the_Hill
{
    public class TestCthLogger : ICthLogger
    {
        public void Info(string message)
        {
            Console.WriteLine("Info - " + message);
        }

        public void Warning(string message)
        {
            Console.WriteLine("Warning - " + message);
        }

        public void Error(string message)
        {
            Console.WriteLine("Error - " + message);
        }

        public void Debug(string message)
        {
            Console.WriteLine("Debug - " + message);
        }

        public void StartLogging()
        {
        }

        public void CloseLogger()
        {
        }
    }
}