pipeline {
    agent any

    stages {
        stage('Build') {
            steps {
                bat 'dotnet build EmployeeManagement.sln'
            }
        }

        stage('Unit Tests') {
            steps {
                bat 'dotnet test EmployeeManagement.BusinessLogic.Tests/EmployeeManagement.BusinessLogic.Tests.csproj --no-build --verbosity normal'
            }
        }
    }

    post {
        success {
            echo 'Employee Management System pipeline succeeded!'
        }
        failure {
            echo 'Employee Management System pipeline failed. Check the console output for details.'
        }
    }
}
