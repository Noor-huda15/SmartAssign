<div align="center">

# 📚 SmartAssign

**Assign, submit and grade in one place.**

![.NET](https://img.shields.io/badge/.NET-9.0-512BD4?logo=dotnet&logoColor=white)
![ASP.NET Core](https://img.shields.io/badge/ASP.NET_Core-MVC-5C2D91)
![SQL Server](https://img.shields.io/badge/SQL_Server-LocalDB-CC2927)
![AI](https://img.shields.io/badge/AI-Groq-F55036)

</div>

SmartAssign is a web platform that helps teachers manage coursework and helps students keep up with it, from posting an assignment to receiving feedback.

## ✨ Features

**Teachers**
- Create classes, assignments and announcements
- Grade submissions and give feedback
- Get AI grading suggestions (Groq API)
- Check submissions for similarity (plagiarism)
- Export grades

**Students**
- Submit assignment files
- View grades and feedback
- Receive notifications

**Both**
- Questions and answers on assignments

## 🔄 How It Works

1. The teacher creates a class and posts an assignment.
2. Students upload their work.
3. The teacher checks similarity and gets an AI grading suggestion.
4. The teacher gives the final grade and feedback.

## 🛠️ Tech Stack

- ASP.NET Core MVC (.NET 9)
- Entity Framework Core and SQL Server (LocalDB)
- Groq API (`llama-3.3-70b-versatile`)
- EPPlus, PdfPig and Spire.Doc

## 🚀 Getting Started

### Requirements

- [.NET 9 SDK](https://dotnet.microsoft.com/download/dotnet/9.0)
- SQL Server LocalDB (included with Visual Studio)
- A [Groq API key](https://console.groq.com/keys) for AI grading suggestions

### Setup

```bash
git clone https://github.com/YOUR-USERNAME/SmartAssign.git
cd SmartAssign

dotnet tool install --global dotnet-ef
dotnet user-secrets init
dotnet user-secrets set "Groq:ApiKey" "your-api-key"

dotnet ef database update
dotnet run
```

Then open the address shown in the terminal.

## 📁 Project Structure

```
Controllers/   Request handling
Models/        Data classes
Views/         Razor pages
Services/      Login and notifications
Data/          Database context
Migrations/    Database schema
wwwroot/       Static files and uploads
```

## ⚠️ Note

This is a learning project. Passwords are stored in plain text, so do not use real passwords or deploy it publicly without fixing this.
