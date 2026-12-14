# BusinessEsbjerg Holiday Planner

## Link for deployed system

[Swagger](https://holidayplanner-api.fly.dev/swagger/index.html)

[Client](https://holidayplanner.fly.dev/)

## Security Policies
We make use of both authentication and authorization in our application.

### Authentication
To make sure that passwords aren't saved as plain text in our database, which would be unsafe and make them vulnarable 
to being stolen, we use Argon2id to safely hash our passwords. We also generate a random salt for each password, which 
is stored with the hash.  
When a user logs in, the password they entered is hashed again using the stored salt. Then it is compared to 
the stored hash with CryptographicOperations.FixedTimeEquals to avoid timing-based comparisons.

#### JWT
We use JSON Web Tokens for authentication. When a user logs in, the backend generates a token containing the users 
id, username and role. We set a JWT secret key through an environment variable. This is used to compare and 
validate the tokens generated at login.  
After 1 hour the token expires, and you have to log in again to be able to use the endpoints that require 
authentication.

### Authorization
The application uses role based authorization. The endpoints used to manage users (create, edit and delete) require 
admin authorization. Viewing, approving or declining holiday requests require accountant authorization.

## Current state of project
We have made a program that keeps track of hours worked, allows users to request holiday, and lets accountants accept
or deny requests.
It includes user management, authentication, holiday accounts, work schedules, holiday earning calculations, holiday 
requests, and transaction tracking. 

#### User management
Users can be created and stored in the database. Authentication is implemented using JWT, and the system uses roles to 
distinguish between regular users, administrators and accountants. Authorization is applied to protected API endpoints.

#### Holiday accounts
Each employee has two holiday accounts; one for the first five weeks of holiday, and one for the sixth week. 
Accounts can be created and retrieved through the API, and their balances are calculated based on registered earnings
and transactions.

#### Work schedules
Weekly work schedules can be registered for employees. Work schedule history is used when calculating earned and used 
holiday hours. The calculations support both full-time and part-time employees.
The administrator can also add global rules to the system, that define public holidays. 

#### Holiday earnings
Monthly holiday earnings are calculated based the employee's work schedule, and they are registered separately for the 
two holiday accounts. Expiration dates are applied according to the rules for each type of holiday. Available balances
take earning dates, expiration dates, and the availability rules for the sixth week into account.

#### Holiday requests
Employees can submit holiday requests by specifying a start and end date. Requests are checked for overlapping requests.
A user can cancel their own pending requests. Accountants can approve or reject pending requests. 
When a request is approved, the system checks the available holiday balance and applicable debt rules before creating 
the transactions.

#### Transaction history
Holiday transactions are stored individually, allowing the system to track which earnings and accounts the hours
originate from. The API supports retrieving transaction history for individual accounts. 
A combined transaction overview for each employee has also been implemented. It displays a holiday request as one entry,
even when it is comprised of several holiday earnings.

#### Frontend
The frontend is built with React, and connected to the backend through a generated API client. Login and role-based 
navigation are implemented. The employee dashboard displays holiday earnings and balances, as well as a transaction
history component.

## Testing strategy
We have chosen to use a test-last approach rather that TDD.  
Since this is a relatively large project with several interconnected components, 
we wanted to focus on implementing the functionality and understanding how the 
different parts worked together, before testing that it works.  
As we are still developing our experience with TDD, we felt a test-last approach would allow us to work more naturally 
with the implementation while still ensuring that the functionality was properly tested afterwards.

We use three different types of tests in our application:

- Unit tests
- Integration tests
- End-to-end tests

Using all of these allows us to verify the system in multiple ways, and it helps us identify different errors rather 
quickly.

We chose to setup GitHub Actions pretty early in the process, since we thought it was a good way of making sure 
everything newly made actually works as it should.

## Github Project
We used GitHub Projects throughout the development process to organize tasks and maintain an overview of the project's 
progress.

At the beginning, we created an initial set of issues based on the tasks we already knew needed to be completed. As 
development progressed, we continuously added new issues whenever additional tasks or problems were identified.

We used three columns to track the status of our work: Backlog, In Progress, and Done. Team members assigned themselves 
to the issues they were working on, making it easier to see who was responsible for each task.

We also used issues to create branches, and once a pull request was merged, the corresponding branch was deleted to 
keep the repository organized.

Our pull requests were supported by GitHub Actions, which automatically ran our tests whenever a pull request was 
created or updated. Although we did not enforce mandatory reviews, we reviewed each other's pull requests in 
approximately 95% of cases.
### Middle-way
<img width="878" height="577" alt="Skærmbillede 2026-12-03 103223" src="https://github.com/user-attachments/assets/ff5779e8-bff4-4aee-b354-f286d84fb502" />

### Done
<img width="889" height="602" alt="Skærmbillede 2026-12-03 105446" src="https://github.com/user-attachments/assets/819bfa7b-3d15-4158-88c6-4e4048deef46" />

## Sustainability

## Further work
Although the main functionality has been implemented, some areas have limitations, and may benefit from further testing
or development.
In particular, complex combinations of holiday requests, balance calculations, work schedule changes and expiration
dates may require additional testing.
If we were to continue working on this project, we would implement more authorization checks. For example to ensure  
that users can only view certain information about themselves and not other users' information.  

We would also implement an automatic logout after 1 hour when the token expires, so that the user doesn't get confused 
about why the applictaion suddenly stops working.

If we were to continue working on this project, we would ensure that an employee could choose which holiday account
they would use to request a holiday. In this version of the project, the system uses earnings from both accounts, 
preferring earnings with the nearest expiration date.

## AI disclosure
AI tools have been used throughout the development of this project. The tools used by the group include ChatGPT, Claude, 
Microsoft Copilot and OpenAI Codex (only for styling).  
Our primary use of AI has been as a sparring partner for problem-solving, learning and improving our code. The overall 
architecture and implementation choices has been decided by ourselves.  
AI generated suggestions and code have been critically evaluated and adapted to fit our project's requirements.

### AI-generated files and code
We haven't been using AI to create complete files in the backend. In the frontend, a few smaller components have been 
created by AI, but then usually adapted later anyways.  
AI was used more often to generate small code snippets and more difficult methods, which we have always reviewed and 
often adjusted to work like we wanted.  
AI has been particularly helpful when implementing more complex logic and the more difficult tests (integration and 
end-to-end). We used it to help generate test methods based on our existing methods.  
Additionally, OpenAI Codex was used to do the styling of our application, but only that. We made sure it only created 
and edited an index.css file, and only changed our markup if it were style relevant (like classnames).

### AI for feedback and code review
AI has frequently been used as a sparring partner when discussing potential solutions and evaluating existing 
implementations.  
AI suggestions have never been accepted automatically. We often have long discussions with it to find the best solution 
and to learn and understand what it means.

### AI for brainstorming
AI was used in the beginning to figure out how the project should work and to learn a bit more about the earned holiday
days og hours. We used it to give us examples of which entities we should create.

### AI for text generation
AI has been used to assist with ideas, and language optimisation of the README documentation, although it was all 
written by ourselves. Same with code comments, AI was used for ideas to help the understanding of the code, but 
everything was adjusted and written to our own liking.

## Lighthouse sustanability before and after
The main Lighthouse issue we worked on was Cumulative Layout Shift (CLS). On some pages, content loaded asynchronously and caused other sections to move. We reviewed the main pages and used the same approach wherever this occurred: keeping the primary content in place while other content loads. 

<img width="759" height="783" alt="4c7dfd6d-1a4c-4447-b691-4448d2e02e24" src="https://github.com/user-attachments/assets/2648e509-1752-4020-b461-05f8cc6c3778" />

Lighthouse on /accountant before.
This shows that loading and rendering are fast. The main problem is Cumulative Layout Shift (CLS). The tables on the page load their data one after another, so boxes appear and push the content below them down. This makes the browser re-calculate the layout multiple times, which waste a lot of processing power on the user's device

To fix this, we made two changes. First, we gave the boxes a fixed height while they are loading, so the page does not jump when the data arrives. Second, we moved the biggest box to the top of the page, so it cannot push other boxes down when it grows. This means the browser has to re-calculate the layout less often, which reduces unnecessary work on the user's device.

<img width="1360" height="1326" alt="image" src="https://github.com/user-attachments/assets/046cdb13-d425-4b7a-9b55-5d98c46511ff" />

**Shared calendar:**
The box whose size changes most when data loads (the calendar itself) was moved to the bottom of the page, so the boxes above it no longer shift. 

## Login

Username:

admin@businessesbjerg.dk

accountant@businessesbjerg.dk

user@businessesbjerg.dk

Password

123

123

123


