// Text of the public info pages (Terms, Privacy, Help & safety, Community guidelines).
// Each section has a heading and either paragraphs ("text") or bullet points ("items").

const CONTACT = "support@ridefixer.example"; // placeholder until a real address exists

const THESIS_NOTE = "Ride Fixer is a student project developed as part of a diploma thesis.";

const LAST_UPDATED = "October 2026";

export const INFO_PAGES = {
  terms: {
    path: "/terms",
    eyebrow: "THE SMALL PRINT",
    title: "Terms of service",
    intro: "These terms explain how Ride Fixer works and what we expect from everyone who uses it.",
    note: THESIS_NOTE,
    updated: LAST_UPDATED,
    sections: [
      {
        heading: "What Ride Fixer is",
        text: [
          "Ride Fixer connects drivers who have free seats with passengers travelling between cities. Drivers post rides, passengers request a seat, and the driver decides who comes along.",
          "Ride Fixer is not a transport company. Each ride is an agreement between the driver and the passengers."
        ]
      },
      {
        heading: "Your account",
        items: [
          "Give your real name and correct contact details.",
          "Keep your password private. You are responsible for what happens in your account.",
          "One person, one account."
        ]
      },
      {
        heading: "Drivers",
        items: [
          "You must hold a valid driving licence and your car must be roadworthy and insured.",
          "Only post rides you really intend to drive, with the correct date, time, seats and price.",
          "If plans change, cancel the ride or let your passengers know in the group chat as early as possible."
        ]
      },
      {
        heading: "Passengers",
        items: [
          "Be at the meeting point on time and keep the driver updated if something changes.",
          "If you cancel a seat request or leave a ride, you can't request that same ride again."
        ]
      },
      {
        heading: "Payments",
        text: [
          "Ride Fixer does not handle payments. The price per seat is shown on each ride, and passengers pay the driver directly as agreed between them."
        ]
      },
      {
        heading: "Ratings and reviews",
        text: [
          "After a completed ride, drivers and passengers can rate each other. Ratings must be honest and based on the ride itself."
        ]
      },
      {
        heading: "Misuse",
        text: [
          "We may remove content or close accounts that break these terms or the Community guidelines."
        ]
      },
      {
        heading: "No guarantees",
        text: [
          "Ride Fixer is provided \"as is\". We do our best to keep it working, but we can't guarantee that every ride takes place or that the service is always available."
        ]
      },
      {
        heading: "Contact",
        text: [`Questions about these terms? Write to ${CONTACT}.`]
      }
    ]
  },

  privacy: {
    path: "/privacy",
    eyebrow: "YOUR DATA",
    title: "Privacy policy",
    intro: "This page explains what information Ride Fixer stores, why, and who can see it.",
    note: THESIS_NOTE,
    updated: LAST_UPDATED,
    sections: [
      {
        heading: "What we store",
        items: [
          "Account details: first and last name, email address, phone number, gender and date of birth.",
          "Your profile photo, if you upload one.",
          "Rides you post or join, seat requests, group chat messages, and ratings and reviews."
        ]
      },
      {
        heading: "Why we store it",
        text: [
          "Only to run the service: to let you log in, show rides, connect drivers and passengers, and display ratings."
        ]
      },
      {
        heading: "Who can see what",
        items: [
          "Other members can see your name, profile photo, gender, age, rating, reviews and number of completed rides.",
          "Members of a ride you're on can read the messages you write in that ride's group chat.",
          "Your email address and phone number are part of your account. The app doesn't show them to other members."
        ]
      },
      {
        heading: "Your password",
        text: [
          "Passwords are stored as secure hashes. Nobody, including us, can read your password."
        ]
      },
      {
        heading: "Sharing",
        text: [
          "We don't sell your information and we don't share it with advertisers or other third parties."
        ]
      },
      {
        heading: "Your choices",
        text: [
          "You can change your profile photo and password at any time on your profile page.",
          `To ask for a copy of your data or for your account to be deleted, write to ${CONTACT}.`
        ]
      }
    ]
  },

  helpSafety: {
    path: "/help-safety",
    eyebrow: "TRAVEL WITH CONFIDENCE",
    title: "Help & safety",
    intro: "A few simple habits that make every shared ride safer and smoother.",
    updated: LAST_UPDATED,
    sections: [
      {
        heading: "Before you request a seat",
        items: [
          "Check the driver's rating and read their reviews.",
          "Look at the car details, the departure time and the driver's notes."
        ]
      },
      {
        heading: "Before you leave",
        items: [
          "Confirm the meeting point in the group chat.",
          "Tell a friend or family member which ride you're taking and when you expect to arrive.",
          "Choose public, well-lit meeting points."
        ]
      },
      {
        heading: "During the ride",
        items: [
          "Wear your seatbelt.",
          "Trust your instincts. If something feels wrong, you don't have to get in, and you can leave the ride."
        ]
      },
      {
        heading: "For drivers",
        items: [
          "Make sure your car and documents are in order before every trip.",
          "Keep your passengers updated in the group chat if you're running late or plans change."
        ]
      },
      {
        heading: "In an emergency",
        text: [
          "Call 112, the emergency number in North Macedonia and across the EU."
        ]
      },
      {
        heading: "Need help with the app?",
        text: [`Write to ${CONTACT}.`]
      }
    ]
  },

  communityGuidelines: {
    path: "/community-guidelines",
    eyebrow: "GOOD COMPANY",
    title: "Community guidelines",
    intro: "Ride Fixer works because people treat each other well. These guidelines apply to everyone.",
    updated: LAST_UPDATED,
    sections: [
      {
        heading: "Be respectful",
        text: [
          "Treat everyone with courtesy, on the road and in the chat. No harassment, threats or discrimination of any kind."
        ]
      },
      {
        heading: "Be reliable",
        items: [
          "Be on time.",
          "Only post rides you'll really drive, and only request seats you'll really take.",
          "If plans change, cancel early and let the group know."
        ]
      },
      {
        heading: "Be honest",
        items: [
          "Keep your profile and ride details accurate.",
          "Leave reviews that are fair, kind and about the ride itself."
        ]
      },
      {
        heading: "Respect privacy",
        text: [
          "Don't share other people's personal information, in chats, reviews or anywhere else."
        ]
      },
      {
        heading: "Keep it clean",
        text: [
          "No spam, advertising or offensive content in chats, notes or reviews."
        ]
      },
      {
        heading: "When things go wrong",
        text: [
          `Accounts that repeatedly break these guidelines may be removed. To report a problem, write to ${CONTACT}.`
        ]
      }
    ]
  }
};

// order used for the "More information" links at the bottom of each page
export const INFO_PAGE_ORDER = ["terms", "privacy", "helpSafety", "communityGuidelines"];
